using CS.Base.Utilities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace AzureADOtpCustomEmail
{
    public class OnOtpSend_CustomEmailSendGrid
    {
        private readonly ILogger<OnOtpSend_CustomEmailSendGrid> _logger;

        public OnOtpSend_CustomEmailSendGrid(ILogger<OnOtpSend_CustomEmailSendGrid> logger)
        {
            _logger = logger;
        }

        [Function("OnOtpSend_CustomEmailSendGrid")]
        public async Task<IActionResult> RunAsync([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
        {
            _logger.LogInformation("C# HTTP trigger function processed a request.");

            // Get the request body
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            /*JsonNode jsonPayload = JsonNode.Parse(requestBody)!;

            // Get OTP and mail to
            string emailTo = jsonPayload["data"]!["otpContext"]!["identifier"]!.ToString();
            string otp = jsonPayload["data"]!["otpContext"]!["onetimecode"]!.ToString();*/

            var payload = JsonSerializer.Deserialize<EmailOtpSendEvent>(requestBody);

            var emailTo = payload?.data?.otpContext?.identifier;
            var otp = payload?.data?.otpContext?.oneTimeCode;

            // Send email
            await SendEmailAsync(emailTo, otp);

            // Prepare response
            ResponseObject responseData = new ResponseObject("microsoft.graph.OnOtpSendResponseData");
            responseData.Data.Actions = new List<ResponseAction>() { new ResponseAction(
                "microsoft.graph.OtpSend.continueWithDefaultBehavior") };

            return new OkObjectResult(responseData);
        }
        private async Task SendEmailAsync(string emailTo, string code)
        {
            // Get app settings
            var apiKey = Environment.GetEnvironmentVariable("mail_sendgridKey");
            var sender = Environment.GetEnvironmentVariable("mail_sender");
            var senderName = Environment.GetEnvironmentVariable("mail_senderName");
            var template = Environment.GetEnvironmentVariable("mail_template");

            _logger.LogInformation($"Sending OTP to {emailTo}");

            try
            {
                if (!string.IsNullOrEmpty(apiKey))
                {
                    var client = new HttpClient();
                    var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
                    request.Headers.Add("Authorization", $"Bearer {apiKey}");

                    SendGridMessage msg = new SendGridMessage()
                    {
                        template_id = template,
                        from = new Person { email = sender, name = senderName },
                        personalizations = new List<Personalization> {
                            new Personalization(emailTo, code)
                        }
                    };

                    var json = JsonSerializer.Serialize(msg);

                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await client.SendAsync(request);
                    _logger.LogInformation($"Sendgrid response: {response.StatusCode}");
                    response.EnsureSuccessStatusCode();
                    _logger.LogInformation(await response.Content.ReadAsStringAsync());
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex.Message);
            }
        }

        [Function("GenerateTenantId")]
        public async Task<HttpResponseData> GenerateTenantId(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            _logger.LogInformation("Entra Attribute Collection Triggered.");

            // 1. CONFIGURATION
            string tenantAttributeName = Environment.GetEnvironmentVariable("TenantIdAttributeName")
                                         ?? "extension_YOURAPPID_TenantId";

            // 2. GENERATE ID
            string newTenantId = PublicIdGenerator.GenerateWithTimestamp("LCE");
            //string newTenantId = Guid.NewGuid().ToString();

            // 3. CONSTRUCT RESPONSE OBJECT
            // We use concrete classes to ensure "@type" is serialized correctly
            var responseObj = new GraphResponse
            {
                Data = new GraphResponseData
                {
                    Type = "microsoft.graph.onAttributeCollectionSubmitResponseData",
                    Actions = new List<GraphAction>
                {
                    new GraphAction
                    {
                        Type = "microsoft.graph.attributeCollectionSubmit.continueWithDefaultBehavior",
                        AttributeContext = new GraphAttributeContext
                        {
                            Type = "microsoft.graph.attributeCollectionSubmit.attributeContext",
                            ModifiedAttributeValues = new List<GraphAttributeValue>
                            {
                                new GraphAttributeValue
                                {
                                    Key = tenantAttributeName,
                                    Value = newTenantId
                                }
                            }
                        }
                    }
                }
                }
            };

            // 4. SERIALIZE AND WRITE RESPONSE manually
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");

            var jsonString = System.Text.Json.JsonSerializer.Serialize(responseObj);

            await response.WriteStringAsync(jsonString);

            return response;
        }

        [Function("SetCityOLD")]
        public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            _logger.LogInformation("=== SetCity Function Started ===");

            try
            {
                // 1. LOG THE INCOMING REQUEST
                // This helps you see if Azure is actually calling you
                string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
                _logger.LogInformation($"Incoming Request Body: {requestBody}");

                // 2. DEFINE THE PREFILL VALUES
                // Ensure "city" is selected in your User Flow attributes!
                var inputs = new Dictionary<string, object>
            {
                { "city", "Hyderabad" }, 
                // { "postalCode", "500001" } // Example of adding more
            };

                _logger.LogInformation($"Setting city to: {inputs["city"]}");

                // 3. BUILD THE RESPONSE OBJECT
                // We use specific classes to ensure the JSON structure is perfect
                var responseObj = new ResponseRoot1
                {
                    Data = new ResponseData1
                    {
                        // CRITICAL: Must be "@type", not "type"
                        Type = "microsoft.graph.onAttributeCollectionStartResponseData",
                        Actions = new List<ResponseAction1>
                    {
                        new ResponseAction1
                        {
                            Type = "microsoft.graph.attributeCollectionStart.setPrefillValues",
                            Inputs = null
                        }
                    }
                    }
                };

                // 4. SERIALIZE MANUALLY
                // This guarantees the output JSON is exactly what Entra expects
                var response = req.CreateResponse(HttpStatusCode.OK);
                response.Headers.Add("Content-Type", "application/json; charset=utf-8");

                var jsonString = JsonSerializer.Serialize(responseObj);

                _logger.LogInformation($"Outgoing Response Body: {jsonString}");

                await response.WriteStringAsync(jsonString);

                _logger.LogInformation("=== SetCity Function Completed Successfully ===");
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError($"CRITICAL ERROR in SetCity: {ex.Message}");
                _logger.LogError(ex.StackTrace);

                // Return 500 so Entra knows it failed (and logs it in Audit Logs)
                var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
                await errorResponse.WriteStringAsync("Internal Server Error");
                return errorResponse;
            }
        }
    }
    // === HELPER CLASSES FOR JSON SERIALIZATION ===
    // These attributes ensure the JSON keys match Microsoft Graph requirements exactly.

    public class ResponseRoot1
    {
        [JsonPropertyName("data")]
        public ResponseData1 Data { get; set; }
    }

    public class ResponseData1
    {
        [JsonPropertyName("@type")] // <--- THIS WAS LIKELY YOUR ISSUE
        public string Type { get; set; }

        [JsonPropertyName("actions")]
        public List<ResponseAction1> Actions { get; set; }
    }

    public class ResponseAction1
    {
        [JsonPropertyName("@type")] // <--- THIS TOO
        public string Type { get; set; }

        [JsonPropertyName("inputs")]
        public Dictionary<string, object> Inputs { get; set; }
    }
    public class ResponseObject1
    {
        public Data1 data { get; set; }
    }

    [JsonObject]
    public class Data1
    {
        [JsonProperty("@odata.type")]
        public string type { get; set; }
        public List<SetPrefillValuesAction> actions { get; set; }
    }

    [JsonObject]
    public class SetPrefillValuesAction
    {
        [JsonProperty("@odata.type")]
        public string type { get; set; }
        public Dictionary<string, object> inputs { get; set; }
    }
    public class ResponseObject
    {
        [JsonPropertyName("data")]
        public Data Data { get; set; }

        public ResponseObject(string dataType)
        {
            Data = new Data(dataType);
        }
    }

    public class Data
    {
        [JsonPropertyName("@odata.type")]
        public string DataType { get; set; }
        [JsonPropertyName("actions")]
        public List<ResponseAction> Actions { get; set; }

        public Data(string dataType)
        {
            DataType = dataType;
        }
    }

    public class ResponseAction
    {
        [JsonPropertyName("@odata.type")]
        public string DataType { get; set; }

        public ResponseAction(string dataType)
        {
            DataType = dataType;
        }
    }

    public class EmailTemplate
    {
        public static string GenerateBody(string oneTimeCode)
        {
            return @$"<html><body>
            <div style='background-color: #1F6402!important; padding: 15px'>
                <table>
                <tbody>
                    <tr>
                        <td colspan='2' style='padding: 0px;font-family: ""Segoe UI Semibold"", ""Segoe UI Bold"", ""Segoe UI"", ""Helvetica Neue Medium"", Arial, sans-serif;font-size: 17px;color: white;'>Woodgrove Groceries live demo</td>
                    </tr>
                    <tr>
                        <td colspan='2' style='padding: 15px 0px 0px;font-family: ""Segoe UI Light"", ""Segoe UI"", ""Helvetica Neue Medium"", Arial, sans-serif;font-size: 35px;color: white;'>Your Woodgrove verification code</td>
                    </tr>
                    <tr>
                        <td colspan='2' style='padding: 25px 0px 0px;font-family: ""Segoe UI"", Tahoma, Verdana, Arial, sans-serif;font-size: 14px;color: white;'> To access <span style='font-family: ""Segoe UI Bold"", ""Segoe UI Semibold"", ""Segoe UI"", ""Helvetica Neue Medium"", Arial, sans-serif; font-size: 14px; font-weight: bold; color: white;'>Woodgrove Groceries</span>'s app, please copy and enter the code below into the sign-up or sign-in page. This code is valid for 30 minutes. </td>
                    </tr>
                    <tr>
                        <td colspan='2' style='padding: 25px 0px 0px;font-family: ""Segoe UI"", Tahoma, Verdana, Arial, sans-serif;font-size: 14px;color: white;'>Your account verification code:</td>
                    </tr>
                    <tr>
                        <td style='padding: 0px;font-family: ""Segoe UI Bold"", ""Segoe UI Semibold"", ""Segoe UI"", ""Helvetica Neue Medium"", Arial, sans-serif;font-size: 25px;font-weight: bold;color: white;padding-top: 5px;'>
                        {{oneTimeCode}}</td>
                        <td rowspan='3' style='text-align: center;'>
                            <img src='https://woodgrovedemo.com/custom-email/shopping.png' style='border-radius: 50%; width: 100px'>
                        </td>
                    </tr>
                    <tr>
                        <td style='padding: 25px 0px 0px;font-family: ""Segoe UI"", Tahoma, Verdana, Arial, sans-serif;font-size: 14px;color: white;'> If you didn't request a code, you can ignore this email. </td>
                    </tr>
                    <tr>
                        <td style='padding: 25px 0px 0px;font-family: ""Segoe UI"", Tahoma, Verdana, Arial, sans-serif;font-size: 14px;color: white;'> Best regards, </td>
                    </tr>
                    <tr>
                        <td>
                            <img src='https://woodgrovedemo.com/Company-branding/headerlogo.png' height='20'>
                        </td>
                        <td style='font-family: ""Segoe UI"", Tahoma, Verdana, Arial, sans-serif;font-size: 14px;color: white; text-align: center;'>
                            <a href='https://woodgrovedemo.com/Privacy' style='color: white; text-decoration: none;'>Privacy Statement</a>
                        </td>
                    </tr>
                </tbody>
                </table>
            </div>
            </body></html>";
        }
    }

    /********* SendGrid data ********/
    public class SendGridMessage
    {
        public List<Personalization> personalizations { get; set; }
        public string template_id { get; set; }
        public Person from { get; set; }

        public override string ToString()
        {
            return System.Text.Json.JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    public class Personalization
    {
        public Personalization(string to, string otp)
        {
            this.to = new List<Person>() { new Person() { email = to } };
            this.dynamic_template_data = new DynamicTemplateData() { otp = otp, appName = "MyLEXPilot" };
        }

        public List<Person> to { get; set; }
        public DynamicTemplateData dynamic_template_data { get; set; }
    }

    public class DynamicTemplateData
    {
        public string otp { get; set; }
        public string appName { get; set; }
    }

    public class Person
    {
        public string email { get; set; }

        [System.Text.Json.Serialization.JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string name { get; set; }
    }
    public class EmailOtpSendEvent
    {
        public string type { get; set; }
        public string source { get; set; }
        public EmailOtpSendData data { get; set; }
    }

    public class EmailOtpSendData
    {
        public OtpContext otpContext { get; set; }
        public string tenantId { get; set; }
        public AuthenticationContext authenticationContext { get; set; }
    }

    public class OtpContext
    {
        public string identifier { get; set; }
        public string oneTimeCode { get; set; }
    }

    public class AuthenticationContext
    {
        public string correlationId { get; set; }
        public string requestType { get; set; }
    }

    // === HELPER CLASSES FOR JSON SERIALIZATION ===

    public class GraphResponse
    {
        [JsonPropertyName("data")]
        public GraphResponseData Data { get; set; }
    }

    public class GraphResponseData
    {
        // This attribute ensures the property appears as "@type" in the JSON
        [JsonPropertyName("@type")]
        public string Type { get; set; }

        [JsonPropertyName("actions")]
        public List<GraphAction> Actions { get; set; }
    }

    public class GraphAction
    {
        [JsonPropertyName("@type")]
        public string Type { get; set; }

        [JsonPropertyName("attributeContext")]
        public GraphAttributeContext AttributeContext { get; set; }
    }

    public class GraphAttributeContext
    {
        [JsonPropertyName("@type")]
        public string Type { get; set; }

        [JsonPropertyName("modifiedAttributeValues")]
        public List<GraphAttributeValue> ModifiedAttributeValues { get; set; }
    }

    public class GraphAttributeValue
    {
        [JsonPropertyName("key")]
        public string Key { get; set; }

        [JsonPropertyName("value")]
        public string Value { get; set; }
    }
}
