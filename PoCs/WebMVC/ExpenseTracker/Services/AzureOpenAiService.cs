using System;
using System.Threading.Tasks;
using Azure;
using Azure.AI.OpenAI;
using Azure.Identity;
using CS.Common.Options;
using ExpenseTracker.Models;
using Microsoft.Extensions.Configuration;
using OpenAI.Chat;

namespace ExpenseTracker.Services
{
    public class AzureOpenAiService
    {
        private readonly AzureOpenAIClient _azureOpenAIClient;
        private readonly ChatClient _chatClient;

        public AzureOpenAiService(IConfiguration configuration)
        {
            string azureOpenAiEndpoint = configuration["AzureOpenAI:Endpoint"];
            string azureOpenAiKey = configuration["AzureOpenAI:ApiKey"];
            string _deploymentName = configuration["AzureOpenAI:DeploymentName"];

            var clientOptions = new AzureOpenAIClientOptions();

            clientOptions.NetworkTimeout = TimeSpan.FromMinutes(4);

            _azureOpenAIClient = new(
                new Uri(azureOpenAiEndpoint),
                new AzureKeyCredential(azureOpenAiKey),
                options: clientOptions);
            
            _chatClient =
                _azureOpenAIClient.GetChatClient(deploymentName: _deploymentName);
        }

        public async Task<string> GetExpenseInsightsAsync(List<Expense> expenses)
        {
            string expenseSummary = string.Join("\n", expenses.Select(e => $"{e.Date.ToShortDateString()} - {e.Category}: ${e.Amount}"));

            try
            {
                OpenAI.Chat.ChatCompletionOptions ccOptions = new()
                {
                    //ResponseFormat = ChatResponseFormat.CreateTextFormat,
                    Temperature = (float?)0.2,
                    //MaxTokens = 16383,
                    FrequencyPenalty = 0,
                    PresencePenalty = 0,
                    TopP = (float)0.01
                };

                SystemChatMessage sm = 
                    new SystemChatMessage("Analyze these expenses and provide insights.");

                UserChatMessage um = new UserChatMessage(expenseSummary);

                ChatMessage[] chatMessages = new ChatMessage[] { sm, um };

                ChatCompletion completion = _chatClient.CompleteChat(chatMessages, ccOptions);

                return completion.Content[0].Text;
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }
    }
}
