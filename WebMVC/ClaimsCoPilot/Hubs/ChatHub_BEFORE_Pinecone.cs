using Azure.AI.OpenAI;
using CS.Infra.Pinecone;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using OpenAI;
using System.Threading.Channels;
using OpenAI.Chat;
using ChatMessage = OpenAI.Chat.ChatMessage;
using OpenAIClient = OpenAI.OpenAIClient;
using System.ClientModel;
using CS.Base.Domain.DocumentAI.Models;
using CS.Base.Helpers.Rag;
using System.Text.RegularExpressions;

namespace DocuGENIE.Hubs
{
    public class ChatHub_BEFORE_Pinecone : Hub
    {
        // Usually in a service or directly in ChatHub
        private readonly HttpClient _httpClient;
        private readonly string _openAiApiKey;
        private readonly PineconeRagService _pineconeRagService;

        private readonly OpenAIClient _openAIClient;
        public ChatHub_BEFORE_Pinecone(PineconeRagService pineconeRagService, IConfiguration config)
        {
            _pineconeRagService = pineconeRagService;
            _openAiApiKey = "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"/*config["OpenAI:ApiKey"]*/;
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("https://api.openai.com/v1")
            };
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _openAiApiKey);

            _openAIClient = new OpenAIClient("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");
        }
        public async Task SendMessage(string user, string message)
        {
            // Echo message to all clients (optional)
            await Clients.All.SendAsync("ReceiveMessage", user, message);
        }

        public async Task StreamAIResponse(string casePublicId, string question, string responseId)
        {
            string contextText = @"
First Notice of Loss – Slip and Fall Claim #1
Incident Report
Insured: Green Valley Supermarkets, Inc.
Policy #: GL-7845632-2025
Date of Loss: September 2, 2025
Reported by: Store Manager – Maria Torres

Loss Description
Description: Claimant alleges they slipped on a wet floor near the produce section of Green Valley Supermarket. No caution signs were visible at the time.
Loss Location Address: Green Valley Supermarket, 1125 Broad Street, Richmond, VA 23220

Claimant Information
Name: James Richardson
Address: 3421 Willow Creek Dr., Apt. 14, Richmond, VA 23228
Date of Birth: 05/11/1984
Phone Number: (804) 555-2873
Employed by: Dominion Packaging Co.
Occupation: Forklift Operator

Injury Information
Injury Complaint: Lower back pain and left wrist pain
Any Medical Care at Time of Incident: Store staff provided ice pack
Any Emergency Medical Services Called: Yes, EMS responded to the scene
Taken to Hospital: Yes, transported by EMS to VCU Medical Center ER

Attorney
N/A

Witness
Name: Sarah Connors
Address: 128 Brookview Rd., Richmond, VA 23229
Phone Number: (804) 555-6482

🚑 
Emergency Medical Services Report
Provider: Richmond City EMS
Date of Service: September 2, 2025
Incident Location: Green Valley Supermarket – 1125 Broad Street, Richmond, VA
Patient: James Richardson
DOB: 05/11/1984
Phone: (804) 555-2873

Chief Complaint:

Patient reports lower back pain and left wrist pain after alleged slip and fall in supermarket produce aisle.
Initial Assessment / Vitals (at scene):
•	Blood Pressure: 132/84 mmHg
•	Heart Rate: 92 bpm
•	Respiratory Rate: 18/min, unlabored
•	Oxygen Saturation: 98% on room air
•	Patient alert and oriented, ambulatory with mild limp
Treatment Provided:
•	Applied cold pack to left wrist
•	Immobilized wrist with soft splint for transport
•	Assisted patient onto stretcher, transported to VCU Medical Center ER
•	No medications administered on scene

Disposition:

Transported by ambulance to VCU Medical Center ER.
Charges:

Service	Code	Charge
Basic Life Support Transport	A0429	$450.00
Emergency Assessment	A0428	$125.00
Supplies (splint, ice pack)	A0382	$75.00
Total Charges: $650.00


VCU Medical Center – Emergency Department Visit Summary

Patient: James Richardson
DOB: 05/11/1984
Date of Service: September 2, 2025
Attending Physician: Dr. Karen Liu, MD

Reason for Visit:
Evaluation of injuries sustained after slip and fall at supermarket.

Examination & Findings:

•	Patient alert and cooperative, reports lower back soreness and left wrist pain
•	Physical exam: mild tenderness over lumbar area, full range of motion preserved
•	Left wrist: mild swelling, no deformity, no instability
•	X-rays: lumbar spine and left wrist – no fractures, dislocations, or muscle/skeletal damage
•	Neuro exam: normal reflexes and sensation



Diagnosis:
•	Lumbar muscle strain (M54.5)
•	Left wrist sprain (S63.502A)

Treatment & Discharge Plan:

•	Ibuprofen 600mg prescribed, every 8 hours as needed for pain
•	Ice and rest recommended
•	Use of wrist brace for comfort for 5–7 days
•	No lifting over 15 lbs for 1 week
•	Follow up with primary care physician if symptoms persist longer than 10 days

Disposition:

Discharged home in stable condition with self-care instructions.



Witness Interview Transcript


Claim: Slip and Fall – James Richardson
Witness: Sarah Connors
Date of Interview: September 4, 2025
Location: Phone Interview
Conducted by: Bill Longmire, Claims Adjuster



Adjuster (Bill Longmire): Good afternoon, Ms. Connors. My name is Bill Longmire, and I’m a claims adjuster with Green Valley Supermarkets’ insurance carrier. I appreciate you taking some time to give me your statement regarding the incident that occurred on September 2nd. Do I have your permission to record this interview?

Witness (Sarah Connors): Yes, that’s fine.

Adjuster: Thank you. To start, can you confirm your name and address for the record?

Witness: Sure. My name is Sarah Connors. I live at 128 Brookview Road in Richmond, Virginia.

Adjuster: Thank you. Now, Ms. Connors, can you describe what you saw at the Green Valley Supermarket that day?

Witness: I was shopping in the produce section, near the apples, when I noticed a man — later I learned his name is James Richardson — looking around kind of oddly. It caught my attention because he didn’t seem focused on shopping.

Adjuster: What do you mean by “oddly”?

Witness: Well, he wasn’t really looking at the produce. He kept glancing around, and at one point, he even looked directly at the ceiling cameras. It struck me as unusual.

Adjuster: Did you see how the fall occurred?

Witness: Yes. He walked over to a small wet spot on the floor, but instead of stepping around it — like I and a few others did — he seemed to place his foot directly on it. Honestly, it almost looked intentional. He slipped and went down, but it didn’t look like a natural fall to me. He landed on his side, but I noticed his arms went out like he was bracing in advance, like he knew it was coming.

Adjuster: Did you see anyone else in the immediate area?

Witness: Yes, there were a few of us, and I remember another shopper saying right away, “Why didn’t he walk around it?” I thought the same thing. The spill wasn’t that big, and it was obvious.

Adjuster: Did you hear anything Mr. Richardson said after the fall?

Witness: Yes. When employees came over, he kept talking about how badly he was hurt, but he kept looking toward the manager, almost like he was trying to make sure they were paying attention. One strange thing — before he even stood up, he said, “I’m going to need to see a doctor for this,” which felt kind of rehearsed.

Adjuster: Did you notice any other concerning behavior?

Witness: After he was helped up, he was walking without much trouble when he thought no one was watching. But when the manager came back with paperwork, he started limping dramatically again. That really stood out to me.

Adjuster: Thank you. That’s very helpful. Is there anything else you’d like to add?

Witness: Just that I’ve seen people fall before, and this didn’t seem genuine. It seemed like he wanted it to happen.

Adjuster: I appreciate your honesty, Ms. Connors. This concludes the recorded interview.


Primary Care Visit Summary

Provider: Dominion Family Medicine Associates
Physician: Dr. Ian Jamison, MD
Date of Visit: September 12, 2025
Patient: James Richardson
DOB: 05/11/1984
Phone: (804) 555-2873

Reason for Visit:
Follow-up after ER visit on September 2, 2025. Patient presents for ongoing complaints of lower back discomfort and intermittent left wrist pain.

Patient History / Subjective Complaints (per patient statement):
•	Patient reports persistent soreness in lower back, worsened by bending and lifting.
•	Notes occasional stiffness and mild swelling in left wrist.
•	During narrative, patient stated that his back was injured on August 30, 2025, while moving heavy inventory at his workplace, Dominion Packaging Co. He reports that he “pulled something” while lifting boxes. He mentioned continued soreness in his left wrist from an earlier work accident back in 2024. 

Examination Findings:
•	Lumbar region: tenderness noted over paraspinal muscles, no deformity, no neurologic deficits
•	Range of motion: slightly limited with forward flexion due to pain
•	Left wrist: full range of motion, mild residual tenderness, no instability, normal grip strength
Assessment / Diagnosis:


•	Lumbar muscle strain (M54.5), work-related per patient report (onset August 30, 2025)
•	Left wrist sprain (S63.502D), improving

Treatment & Plan:

•	Continue NSAIDs (Ibuprofen 600mg as needed)
•	Prescribed muscle relaxant: Cyclobenzaprine 10mg, at bedtime for 7 days
•	Advised continued rest and avoidance of heavy lifting for 2 more weeks
•	Physical therapy referral for lumbar strengthening and mobility exercises
•	Follow-up appointment in 3 weeks (or sooner if symptoms worsen)



";
            
            // 3️⃣ Construct prompt for OpenAI
            var combinedPrompt = $"""
                You are a claims assistant. Answer the question using the context. Your answer should have sections, each section in bold and then suggest next action.

                Context:
                {contextText}

                Question:
                {question}
                """;

            var chatClient = _openAIClient.GetChatClient("gpt-4.1");

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a legal assistant. Use the uploaded legal document to answer questions."),
                new UserChatMessage(combinedPrompt)
            };

            var completionUpdates = chatClient.CompleteChatStreamingAsync(messages);
            var responseBuilder = new StringBuilder();

            //await Clients.Caller.SendAsync("ReceiveContextText", responseId, htmlContext);

            //var thoughtHtml = GenerateThoughtProcessSummary(retrievedChunks, question);
            //await Clients.Caller.SendAsync("ReceiveThoughtProcess", responseId, thoughtHtml);

            Console.Write($"[ASSISTANT]: ");

            // 4️⃣ Stream back response as it is generated
            await foreach (var update in completionUpdates)
            {
                if (update.ContentUpdate.Count > 0)
                {
                    var content = update.ContentUpdate[0].Text;
                    responseBuilder.Append(content);
                    Console.Write(content);
                    await Clients.Caller.SendAsync("ReceiveAIResponse", content);
                }
            }
        }

        // This will be used to stream AI responses
        public async Task StreamAIResponse_OLD(string casePublicId, string question)
        {
            // (Optional) validate user, get case context, etc.

            // Step 1: Get top matching chunks from Pinecone
            var topChunks = await _pineconeRagService.QueryAsync(question, casePublicId, topK: 5);

            var contextText = string.Join("\n---\n", topChunks);

            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _openAiApiKey);

                string requestBody1 = $@"
{{
  ""model"": ""gpt-4.1"",
  ""input"": [
    {{
      ""role"": ""system"",
      ""content"": [
        {{
          ""type"": ""input_text"",
          ""text"": ""You are a legal assistant. Use the uploaded legal document to answer questions.""
        }}
      ]
    }},
    {{
      ""role"": ""user"",
      ""content"": [
        {{
          ""type"": ""input_text"",
          ""text"": ""{contextText.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n")}""
        }}
      ]
    }},
    {{
      ""role"": ""user"",
      ""content"": [
        {{
          ""type"": ""input_text"",
          ""text"": ""{question.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n")}""
        }}
      ]
    }}
  ]
}}";

                var content1 = new StringContent(requestBody1, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync("https://api.openai.com/v1/responses", content1);
                //string responseContent = await response.Content.ReadAsStringAsync();

                //JObject parsedJson = JObject.Parse(responseContent);
                //var answer = parsedJson["output"][0]["content"][0]["text"].ToString();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var reader = new StreamReader(stream);

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    if (line.StartsWith("data: "))
                    {
                        var json = line.Substring("data: ".Length);
                        if (json == "[DONE]")
                        {
                            await Clients.Caller.SendAsync("ReceiveAIResponse", "[DONE]");
                            break;
                        }

                        var document = JsonDocument.Parse(json);
                        var token = document.RootElement
                            .GetProperty("choices")[0]
                            .GetProperty("delta")
                            .GetProperty("content")
                            .GetString();

                        if (!string.IsNullOrEmpty(token))
                        {
                            await Clients.Caller.SendAsync("ReceiveAIResponse", token);
                        }
                    }
                }

                /*Console.WriteLine("Response:");
                Console.WriteLine(responseContent);*/
                try
                {
                    
                }
                catch (Exception ex)
                {
                    await Clients.Caller.SendAsync("ReceiveAIResponse", $"[ERROR]: {ex.Message}");
                }
            }

            /*string requestBody = $@"
            {{
              ""model"": ""gpt-40"",
              ""stream"": ""true"",
              ""input"": [
                {{
                  ""role"": ""system"",
                  ""content"": [
                    {{
                      ""type"": ""input_text"",
                      ""text"": ""You are a legal assistant. Use the uploaded legal document to answer questions.""
                    }}
                  ]
                }},
                {{
                  ""role"": ""user"",
                  ""content"": [
                    {{
                      ""type"": ""input_text"",
                      ""text"": ""{contextText.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n")}""
                    }}
                  ]
                }},
                {{
                  ""role"": ""user"",
                  ""content"": [
                    {{
                      ""type"": ""input_text"",
                      ""text"": ""{question.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n")}""
                    }}
                  ]
                }}
              ]
            }}";

            var systemMessage = "You are a legal assistant. Use the uploaded legal document to answer questions.";

            var combinedPrompt = $"Context:\n{contextText}\n\nQuestion:\n{question}";*/

            /*var payload = new
            {
                model = "gpt-4o",
                stream = true,
                messages = new[]
                {
                    new { role = "system", content = systemMessage },
                    new { role = "user", content = combinedPrompt }
                }
            };*/

            /*var requestJson = JsonSerializer.Serialize(payload);
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/responses");
            httpRequest.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");

            Console.WriteLine("Request URL: " + _httpClient.BaseAddress + "/chat/completions");
            Console.WriteLine("Authorization: Bearer " + _openAiApiKey.Substring(0, 5) + "...");
            Console.WriteLine("Payload: " + requestJson);*/

            /*try
            {
                using var response = await _httpClient.SendAsync(
                    httpRequest,
                    HttpCompletionOption.ResponseHeadersRead
                );

                response.EnsureSuccessStatusCode();

                using var stream = await response.Content.ReadAsStreamAsync();
                using var reader = new StreamReader(stream);

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    if (line.StartsWith("data: "))
                    {
                        var json = line.Substring("data: ".Length);
                        if (json == "[DONE]")
                        {
                            await Clients.Caller.SendAsync("ReceiveAIResponse", "[DONE]");
                            break;
                        }

                        var document = JsonDocument.Parse(json);
                        var token = document.RootElement
                            .GetProperty("choices")[0]
                            .GetProperty("delta")
                            .GetProperty("content")
                            .GetString();

                        if (!string.IsNullOrEmpty(token))
                        {
                            await Clients.Caller.SendAsync("ReceiveAIResponse", token);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("ReceiveAIResponse", $"[ERROR]: {ex.Message}");
            }*/

            // For demonstration, let's simulate streaming tokens
            /*var tokens = new[]
            {
                "This ", "case ", "involves ", "a ", "property ", "dispute..."
            };

            foreach (var token in tokens)
            {
                await Clients.Caller.SendAsync("ReceiveAIResponse", token);
                await Task.Delay(500); // simulate delay between tokens
            }

            // Signal completion
            await Clients.Caller.SendAsync("ReceiveAIResponse", "[DONE]");*/
        }
        private string HighlightTerms(string text, string question)
        {
            var words = question.Split(new[] { ' ', ',', '.', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .OrderByDescending(w => w.Length); // Longer matches first

            foreach (var word in words)
            {
                var pattern = Regex.Escape(word);
                text = Regex.Replace(text, $@"\b({pattern})\b", "<mark>$1</mark>", RegexOptions.IgnoreCase);
            }

            return text;
        }
        private string GenerateThoughtProcessSummary(List<RetrievedChunk> chunks, string question)
        {
            var bulletItems = chunks
                .Take(3) // limit to top 3
                .Select(chunk => $"""
                    <li>
                        Page <strong>{chunk.PageNumber}</strong> from <em>{chunk.FileName}</em>
                        (Score: {chunk.Score:F2}) — matched relevant legal or financial terminology.
                    </li>
                """);

            return $"""
                <p>🧠 Based on your question: <em>{System.Net.WebUtility.HtmlEncode(question)}</em></p>
                <p>The assistant selected the following pages using semantic similarity:</p>
                <ul>
                    {string.Join("\n", bulletItems)}
                </ul>
                <p>These pages had the highest relevance scores and were used as evidence in formulating the answer.</p>
            """;
        }

    }
    public class ChatRequest
    {
        public string model { get; set; }
        public Message[] messages { get; set; }
    }

    public class Message
    {
        public string role { get; set; }
        public string content { get; set; }
    }
}