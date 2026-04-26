using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureServiceBus
{
    public class AzureServiceBusClient
    {
        string _resourceUri = "";
        string _keyName = "";
        string _keyValue = "";
        public AzureServiceBusClient(string serviceBusName, string queueName, string keyName, string keyValue) 
        {
            _resourceUri = $"https://{serviceBusName}.servicebus.windows.net/{queueName}";
            _keyName = keyName ;
            _keyValue = keyValue ;
        }

        public async Task<string> PostPlainTextMessageToQAsync(string message)
        {
            var httpContent = new StringContent(message, Encoding.UTF8, "text/plain");

            string response = await PostMessageToQAsync(httpContent);

            return response;

        }
        public async Task<string> PostJsonMessageToQAsync(string message)
        {
            var httpContent = new StringContent(JsonConvert.SerializeObject(message), Encoding.UTF8, "application/json");

            string response = await PostMessageToQAsync(httpContent);

            return response;
        }
        private async Task<string> PostMessageToQAsync(HttpContent httpContent) 
        {
            TimeSpan sinceEpoch = DateTime.UtcNow - new DateTime(1970, 1, 1);
            var expiry = Convert.ToString((int)sinceEpoch.TotalSeconds + 120);
            string stringToSign = System.Uri.EscapeDataString(_resourceUri) + "\n" + expiry;
            HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_keyValue));

            var signature = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(stringToSign)));

            string authHeaderValue = String.Format(
                        "SharedAccessSignature sr={0}&sig={1}&se={2}&skn={3}",
                        System.Uri.EscapeDataString(_resourceUri), System.Uri.EscapeDataString(signature),
                        expiry, _keyName);

            HttpClient _httpClient = new HttpClient();

            _httpClient.DefaultRequestHeaders.Add("Authorization", authHeaderValue);


            using var response = 
                await _httpClient.PostAsync(string.Concat(_resourceUri, "/messages"), httpContent);

            if (response.IsSuccessStatusCode == true)
            {
                return "Ok";
            }
            else
            {
                return await response.Content.ReadAsStringAsync(); ;
            }
        }
    }
}
