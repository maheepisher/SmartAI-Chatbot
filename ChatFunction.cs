using System.Net;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using System.Text.Json;

namespace SmartAI.Function
{
    public class ChatFunction
    {
        private readonly ILogger _logger;
        private readonly OpenAIClient _openAIClient;

        public ChatFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<ChatFunction>();

            var key = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");
            var endpoint = Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");

            _openAIClient = new OpenAIClient(new Uri(endpoint), new AzureKeyCredential(key));
        }

        [Function("ChatFunction")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            _logger.LogInformation("Processing chat request.");

            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var userMessage = JsonDocument.Parse(requestBody).RootElement.GetProperty("userMessage").GetString();

            var response = await _openAIClient.GetChatCompletionsAsync(
                new ChatCompletionsOptions
                {
                    Messages =
                    {
                        new ChatRequestSystemMessage("You are a helpful assistant."),
                        new ChatRequestUserMessage(userMessage)
                    },
                    MaxTokens = 200
                });

            var chatResponse = response.Value.Choices[0].Message.Content[0].Text;

            var res = req.CreateResponse(HttpStatusCode.OK);
            await res.WriteAsJsonAsync(new { reply = chatResponse });
            return res;
        }
    }
}
