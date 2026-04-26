using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using CS.Infrastructure.AzureStorage;
using Microsoft.Extensions.DependencyInjection;
using CS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.Json.Serialization;
using Azure;
using Azure.AI.OpenAI;
using OpenAI.Audio;
//using OpenAI.Chat;
using CS.Common.Options;
using OpenAI.Chat;
using CS.Domain.DBEntities.Integration;
using System.Text;
using Newtonsoft.Json;
using System.Collections.Generic;
using CS.Domain.DBEntities.ClaimsManager;
using CS.Domain.Enums;
using CS.Domain.DTO.Integration;
using System.Diagnostics;
using Xabe.FFmpeg;
using Microsoft.AspNetCore.StaticFiles;
using FFMpegCore;
using FFMpegCore.Pipes;
using OpenAI;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace CS.Infrastructure.InventoryTranscription
{
    public class ProcessInventoryRecording
    {
        private static CIGDbService _cigDbService;
        private static Event e;
        public static async Task Run([TimerTrigger("0 */5 * * * *", RunOnStartup = true)] TimerInfo timerInfo, ILogger logger)
        {
            Console.WriteLine($"Job Executed Successfully at {DateTime.Now:F}!");

            var p = new ProcessInventoryRecording();

            string cmCallbackUri = string.Empty;

            var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, true)
                    .AddEnvironmentVariables()
                    .Build();

            var connection = String.Empty;
            var cmConnection = String.Empty;
            connection = config["CS_CIG_DbConnectionString"];

            var sp = new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

            var _cigDBContext = sp.GetService<CIGDbContext>();

            List<Event> events = await _cigDBContext.Event.Where(e => e.IsProcessed == false).ToListAsync() ;

            foreach (Event e in events)
            {
                string eventPublicId = e.PublicId;

                try
                {
                    logger.LogInformation($"Received event : {eventPublicId}");

                    /*var config = new ConfigurationBuilder()
                        .SetBasePath(Directory.GetCurrentDirectory())
                        .AddJsonFile("appsettings.json", true, true)
                        .AddEnvironmentVariables()
                        .Build();

                    var connection = String.Empty;
                    var cmConnection = String.Empty;
                    connection = config["CS_CIG_DbConnectionString"];*/

                    AppSettings aoiOptions = new AppSettings();
                    aoiOptions.ChatDeploymentName = config["AzureOpenAIChatDeploymentName"];
                    aoiOptions.ApiKey = config["AzureOpenAIApiKey"];
                    aoiOptions.Endpoint = config["AzureOpenAIEndpoint"];

                    /*var sp = new ServiceCollection()
                        .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                        .BuildServiceProvider();

                    var _cigDBContext = sp.GetService<CIGDbContext>();*/

                    //e = await _cigDBContext.Event.Where(e => e.PublicId == eventPublicId).FirstAsync();

                    _cigDbService = new CIGDbService(_cigDBContext);

                    string publisherCode = _cigDbService.GetEventPublisher(eventPublicId);

                    Console.WriteLine($"selecting cmCallbackUri for publisherCode : {publisherCode}");

                    switch (publisherCode)
                    {
                        case "cs.webapp.vendor":
                            break;

                        case "genpact.claimsmanager.opsportal":
                        case "tst.genpact.claimsmanager.opsportal":

                            cmCallbackUri = "https://cs-webapi-claimsmanager-tst.azurewebsites.net/api/v1.0/Transcription/";

                            break;

                        case "dev.genpact.claimsmanager.opsportal":

                            cmCallbackUri = "https://cs-webapi-claimsmanager-dev.azurewebsites.net/api/v1.0/Transcription/";

                            break;

                        case "uat.genpact.claimsmanager.opsportal":

                            cmCallbackUri = "https://cs-webapi-claimsmanager-uat.azurewebsites.net/api/v1.0/Transcription/";

                            break;

                        case "prd.genpact.claimsmanager.opsportal":

                            cmCallbackUri = "https://cs-webapi-claimsmanager-prd.azurewebsites.net/api/v1.0/Transcription/";

                            break;
                    }

                    Console.WriteLine($"cmCallbackUri : {cmCallbackUri}");

                    AzureFileShareClient azFileShareClient;

                    var jo = JObject.Parse(e.Payload);

                    logger.LogInformation($"e.Payload : \n {e.Payload}");

                    EventAdditionalProperties eap
                        = _cigDBContext
                            .EventAdditionalProperties
                            .Where(r => r.EventID == e.ID)
                            .FirstOrDefault();

                    string fileName = string.Empty;
                    fileName = eap.PropertyValue;

                    Stream fileStream = new System.IO.MemoryStream();

                    azFileShareClient =
                        new AzureFileShareClient(
                            accountName: config["StorageAccountName"],
                            accountKey: config["StorageAccountKey"],
                            shareName: config["CS_CIG_ShareName"]);//"transcription");

                    logger.LogInformation($"Reading file : {fileName}");

                    fileStream = await azFileShareClient.GetFileStream(
                                directoryName: config["CS_CIG_Transcription"],//"contentinventoryrecording",
                                fileName: fileName);

                    long sizeInBytes = fileStream.Length;

                    // Convert bytes to megabytes (1 MB = 1024 * 1024 bytes)
                    double sizeInMB = (double)sizeInBytes / (1024 * 1024);
                    double oaiWhisperMaxSize = 25;

                    string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName); //"4424904679";

                    if (sizeInMB > oaiWhisperMaxSize)
                    {
                        var homeDir = "/home";
                        var tempDirectoryPath = Path.Combine(homeDir, fileName); // Writes to /home directory in Azure App Service
                                                                                 //Environment.GetEnvironmentVariable("TEMP");
                        string inputFilePath = @$"{tempDirectoryPath}";

                        using (var fStream = new FileStream(tempDirectoryPath, FileMode.Create, FileAccess.Write))
                        {
                            fileStream.CopyTo(fStream);
                        }

                        int chunkDurationInSeconds1 = 600;
                        string ffmpegPath = "ffmpeg.exe";
                        string outputFileTemplate = Path.Combine("/home", $"{fileNameWithoutExtension}_chunk_%03d.mp4");
                        string arguments = $"-i \"{inputFilePath}\" -c copy -map 0 -segment_time {chunkDurationInSeconds1} -f segment \"{outputFileTemplate}\"";
                        ProcessStartInfo processStartInfo = new ProcessStartInfo
                        {
                            FileName = ffmpegPath,
                            Arguments = arguments,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        using (Process process = new Process())
                        {
                            process.StartInfo = processStartInfo;
                            process.Start();

                            // Capture and display FFmpeg output (optional)
                            string output = process.StandardError.ReadToEnd();
                            process.WaitForExit();

                            if (process.ExitCode == 0)
                            {
                                Console.WriteLine("Splitting complete!");
                            }
                            else
                            {
                                Console.WriteLine($"FFmpeg encountered an error: {output}");
                            }
                        }
                    }

                    string transcribedText = string.Empty;

                    if (sizeInMB > oaiWhisperMaxSize)
                    {
                        string[] files = Directory.GetFiles("/home", $"{fileNameWithoutExtension}_chunk*.mp4");

                        var sb = new System.Text.StringBuilder();

                        foreach (var file in files)
                        {
                            Console.WriteLine(Path.GetFileName(file)); // Print the file names

                            FileStream fs = new FileStream(Path.Combine("/home", Path.GetFileName(file)), FileMode.Open, FileAccess.Read);

                            string tt = await p.TranscribeStreamUsingAzureOAI(inStream: fs, fileName: fileName);

                            //Console.WriteLine($"tt : {tt}");

                            sb.AppendLine(tt);
                        }

                        transcribedText = sb.ToString();
                    }
                    else
                    {
                        string tt = await p.TranscribeStreamUsingAzureOAI(inStream: fileStream, fileName: fileName);

                        transcribedText = tt;
                    }

                    Console.WriteLine($"transcribedText : {transcribedText}");

                    AzureSettings azureSettings = config.GetSection("Azure").Get<AzureSettings>();
                    string dbConnection = config["CS_CIG_DbConnectionString"];

                    CS.CIG.Infrastructure.AzureOpenAI.ChatClient chatClient =
                        new CS.CIG.Infrastructure.AzureOpenAI.ChatClient(eventPublicId, azureSettings, dbConnection);

                    string textLines = await chatClient.GetItemLinesFromAudioText(transcribedText);
                    Console.WriteLine(textLines);

                    string linesJson = await chatClient.GetItemsJsonFromItemLines(textLines);
                    Console.WriteLine(linesJson);

                    dynamic dlinesJson = JsonConvert.DeserializeObject<dynamic>(linesJson);

                    IEnumerable<InventoryLines> invLines = JsonConvert.DeserializeObject<IEnumerable<InventoryLines>>(dlinesJson.Inventory.ToString());

                    List<InventoryJson> invJson = new List<InventoryJson>();

                    foreach (InventoryLines invCategory in invLines)
                    {
                        string categLinesJson = JsonConvert.SerializeObject(invCategory);
                        string inventoryJson = await chatClient.GetInventoryJsonFromItemsJson(categLinesJson);
                        dynamic dInvJson = JsonConvert.DeserializeObject<dynamic>(inventoryJson);
                        IEnumerable<InventoryJson> iJson = JsonConvert.DeserializeObject<IEnumerable<InventoryJson>>(dInvJson.Inventory.ToString());
                        invJson.Add(iJson.First());

                    }
                    Console.WriteLine(JsonConvert.SerializeObject(invJson));

                    // Now check who is the subscriber of this Event and then send the results to it's API
                    // For now, from event, find the type and do a case (as in event create API)
                    // NOTE: In app settings, have 1 callback property per case

                    //var joResponse = JObject.Parse(completion.Content[0].Text);

                    var joResponseItems = JsonConvert.SerializeObject(invJson); //joResponse.ContainsKey("Items") ? joResponse["Items"] : null;

                    switch (publisherCode)
                    {
                        case "cs.webapp.vendor":
                            break;

                        case "_genpact.claimsmanager.opsportal":
                        case "_tst.genpact.claimsmanager.opsportal":

                            if (joResponseItems != null)
                            {
                                // Removed!
                            }

                            break;

                        case "dev.genpact.claimsmanager.opsportal":
                        case "genpact.claimsmanager.opsportal":
                        case "tst.genpact.claimsmanager.opsportal":

                            if (joResponseItems != null)
                            {
                                ProcessingResult pr = new ProcessingResult();
                                pr.Status = ProcessingStatus.Success;
                                pr.Data = joResponseItems;

                                HttpClient _httpClient = new HttpClient();

                                var httpContent =
                                    new StringContent(
                                        //JsonConvert.SerializeObject(joResponseItems),
                                        JsonConvert.SerializeObject(pr),
                                        Encoding.UTF8,
                                        "application/json");

                                Console.WriteLine($"sending response to : {cmCallbackUri}{e.PublicId}");

                                var httpResponse = await _httpClient.PostAsync(
                                    $"{cmCallbackUri}{e.PublicId}",
                                    httpContent);

                                string responseContentStreamAssignment = await httpResponse.Content.ReadAsStringAsync();
                                if (httpResponse.IsSuccessStatusCode != true)
                                {
                                    //
                                }
                                else
                                {
                                    //
                                }
                            }

                            break;
                    }

                    EventLog el = await _cigDbService.LogEventProcessing(
                        eventId: e.ID,
                        isSuccessful: true,
                        error: "",
                        outboundPayload: joResponseItems);
                }
                catch (Exception ex)
                {
                    logger.LogInformation($"Error while processing event {eventPublicId} : {ex.Message} at line # {Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')))}");
                    EventLog el = await _cigDbService.LogEventProcessing(
                        eventId: e.ID,
                        isSuccessful: false,
                        error: string.Concat(
                            "Error @ line # ",
                            Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                            " : ",
                            ex.Message),
                        outboundPayload: "");

                    /* Post error to CM */

                    ProcessingResult pr = new ProcessingResult();
                    pr.Status = ProcessingStatus.Error;
                    pr.Description = string.Concat(
                        "Error @ line # ",
                        Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' '))),
                        " : ",
                        ex.Message);

                    HttpClient _httpClient = new HttpClient();

                    var httpContent =
                        new StringContent(
                            JsonConvert.SerializeObject(pr),
                            Encoding.UTF8,
                            "application/json");

                    Console.WriteLine($"sending response to : {cmCallbackUri}{e.PublicId}");

                    var httpResponse = await _httpClient.PostAsync(
                        $"{cmCallbackUri}{e.PublicId}",
                        httpContent);

                    string responseContentStreamAssignment = await httpResponse.Content.ReadAsStringAsync();
                    if (httpResponse.IsSuccessStatusCode != true)
                    {
                        //
                    }
                    else
                    {
                        //
                    }
                }
            }

            
        }

        private async Task<Stream> DownloadAudioFile(string mediaUrl, string contentType)
        {
            var (audioStream, format) = await GetAudioStream(mediaUrl, contentType);

            return audioStream;
        }

        private static readonly HashSet<string> SupportedContentTypes = new()
    {
        "mp3", "mp4", "mpeg", "mpga", "m4a", "wav", "webm"
    };

        private async Task<(Stream audioStream, string format)> GetAudioStream(string audioFileName, string contentType)
        {
            var audioFileStream = await GetFileStreamFromAzure(audioFileName);

            var format = contentType.Substring(6);
            if (SupportedContentTypes.Contains(format))
            {
                return (audioFileStream, format);
            }

            await using (audioFileStream)
            {
                var wavAudioStream = new MemoryStream();
                await ConvertMediaUsingFfmpeg(
                    input: audioFileStream, inputFormat: format,
                    output: wavAudioStream, outputFormat: "wav"
                );
                wavAudioStream.Seek(0, SeekOrigin.Begin);
                return (wavAudioStream, "wav");
            }
        }

        private async Task<Stream> GetFileStreamFromAzure(string fileName)
        {
            AzureFileShareClient azFileShareClient =
                new AzureFileShareClient(
                    accountName: "stcmintegration001",
                    accountKey: "u2q5z7Q7ipZoUZhpZbxqeHyxU3stp3Jxa30su4/osXOfi6lX4t5sL+izFrvjN/VLDGcpRcnZ3kANKi41Zj6UZQ==",
                    shareName: "transcription");

            Stream inFileStream = await azFileShareClient.GetFileStream(
                        directoryName: "contentinventoryrecording",
                        fileName: fileName);

            return inFileStream;
        }
        private async Task<string> TranscribeStreamUsingAzureOAI(Stream inStream, string fileName)
        {
            var azureOpenAIEndpoint = "https://cag-whisper.openai.azure.com";
            string azureOpenAIKey = "a23c97732fc44477b29639c3639ea6a3";
            var azureOpenAIWhisperDeployment = "model-whisper";

            AzureOpenAIClient azureOAIClient = new(new Uri(azureOpenAIEndpoint), new AzureKeyCredential(azureOpenAIKey));

            AudioTranscriptionOptions options = new()
            {
                ResponseFormat = AudioTranscriptionFormat.Simple
            };

            await Task.Delay(10000);

            AudioTranscription audioTranscription =
            await azureOAIClient
                .GetAudioClient(deploymentName: azureOpenAIWhisperDeployment)
                .TranscribeAudioAsync(audio: inStream, audioFilename: fileName, options: options);

            return audioTranscription.Text;
        }
        private async Task ConvertMediaUsingFfmpeg(Stream input, string inputFormat, Stream output, string outputFormat)
        {
            await FFMpegArguments
                .FromPipeInput(new StreamPipeSource(input), options => options
                    .ForceFormat(inputFormat))
                .OutputToPipe(new StreamPipeSink(output), options => options
                    .ForceFormat(outputFormat))
                .ProcessAsynchronously();
        }
    }

    internal class SpeechToTextResponse
    {
        /// <summary>
        ///     The transcribed text of the audio file.
        /// </summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }
}
