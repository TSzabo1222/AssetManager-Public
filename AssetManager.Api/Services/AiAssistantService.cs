using System.Text;
using System.Text.Json;
using AssetManager.Api.Data;
using AssetManager.Api.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AssetManager.Api.Services
{
    /// <summary>
    /// Answers questions about the asset/employee/inventory data by sending a compact
    /// snapshot of the database, together with the user's question, to an external
    /// chat-capable AI model (Anthropic's Messages API by default) and returning its
    /// reply. Configuration lives under the "Ai" section in appsettings.
    /// </summary>
    public class AiAssistantService : IAiAssistantService
    {
        private const int MaxMessageLength = 1000;
        private const int MaxHistoryMessages = 12;
        private const int MaxRowsPerTable = 150;

        private readonly AppDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AiAssistantService> _logger;

        public AiAssistantService(
            AppDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<AiAssistantService> logger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> AskAsync(string message, List<AiChatMessageDto> history, CancellationToken cancellationToken)
        {
            message = (message ?? string.Empty).Trim();
            if (message.Length == 0)
                return "Ask me something about your assets, employees or inventory.";

            if (message.Length > MaxMessageLength)
                message = message[..MaxMessageLength];

            var apiKey = _configuration["Ai:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return "AI search isn't configured yet. Set Ai:ApiKey (for example with " +
                       "\"dotnet user-secrets set Ai:ApiKey <your-key>\" or the Ai__ApiKey " +
                       "environment variable) and restart the API.";
            }

            var model = _configuration["Ai:Model"] ?? "claude-sonnet-4-5-20250929";
            var baseUrl = _configuration["Ai:BaseUrl"] ?? "https://api.anthropic.com/v1/messages";
            var apiVersion = _configuration["Ai:ApiVersion"] ?? "2023-06-01";
            var maxTokens = _configuration.GetValue<int?>("Ai:MaxTokens") ?? 600;

            var systemPrompt = await BuildSystemPromptAsync(cancellationToken);

            // The model requires the conversation to start with a "user" turn, so drop any
            // leading assistant messages (e.g. a canned greeting shown in the chat UI).
            var sanitizedHistory = history.SkipWhile(h => h.Role != "user").ToList();

            var messages = new List<object>();
            foreach (var turn in sanitizedHistory.TakeLast(MaxHistoryMessages))
            {
                var role = turn.Role == "assistant" ? "assistant" : "user";
                var content = (turn.Content ?? string.Empty).Trim();
                if (content.Length == 0) continue;
                if (content.Length > MaxMessageLength) content = content[..MaxMessageLength];
                messages.Add(new { role, content });
            }
            messages.Add(new { role = "user", content = message });

            var requestBody = new
            {
                model,
                max_tokens = maxTokens,
                system = systemPrompt,
                messages
            };

            using var client = _httpClientFactory.CreateClient("ai-assistant");
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, baseUrl);
            httpRequest.Headers.Add("x-api-key", apiKey);
            httpRequest.Headers.Add("anthropic-version", apiVersion);
            httpRequest.Content = new StringContent(
                JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            try
            {
                using var response = await client.SendAsync(httpRequest, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AI service returned HTTP {StatusCode}.", (int)response.StatusCode);
                    return $"The AI service returned an error ({(int)response.StatusCode}). " +
                           "Check that Ai:ApiKey and Ai:Model are set correctly.";
                }

                using var doc = JsonDocument.Parse(body);
                var reply = ExtractText(doc.RootElement);
                return string.IsNullOrWhiteSpace(reply)
                    ? "The AI service didn't return any text for that question."
                    : reply.Trim();
            }
            catch (TaskCanceledException)
            {
                _logger.LogWarning("AI service request timed out or was cancelled.");
                return "The AI service took too long to respond. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI service request failed.");
                return "Couldn't reach the AI service. Please check your internet connection and try again.";
            }
        }

        private static string ExtractText(JsonElement root)
        {
            if (!root.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
                return string.Empty;

            var builder = new StringBuilder();
            foreach (var block in content.EnumerateArray())
            {
                if (block.TryGetProperty("type", out var type) && type.GetString() == "text" &&
                    block.TryGetProperty("text", out var text))
                {
                    builder.Append(text.GetString());
                }
            }
            return builder.ToString();
        }

        private async Task<string> BuildSystemPromptAsync(CancellationToken cancellationToken)
        {
            var assets = await _context.Assets
                .Include(a => a.AssignedToEmployee)
                .Take(MaxRowsPerTable)
                .ToListAsync(cancellationToken);

            var employees = await _context.Employees
                .Take(MaxRowsPerTable)
                .ToListAsync(cancellationToken);

            var inventory = await _context.InventoryItems
                .Take(MaxRowsPerTable)
                .ToListAsync(cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("You are the AI search assistant built into the Asset Manager app.");
            sb.AppendLine("Answer the user's question using ONLY the data snapshot below.");
            sb.AppendLine("If the answer isn't in the data, say so instead of guessing.");
            sb.AppendLine("Keep answers short and to the point (a few sentences, or a short list).");
            sb.AppendLine();

            sb.AppendLine($"ASSETS ({assets.Count} shown):");
            foreach (var a in assets)
            {
                var holder = a.AssignedToEmployee?.FullName ?? "unassigned";
                sb.AppendLine($"- {a.Name} | type: {a.Type} | serial: {a.SerialNumber} | status: {a.Status} | holder: {holder}");
            }

            sb.AppendLine();
            sb.AppendLine($"EMPLOYEES ({employees.Count} shown):");
            foreach (var e in employees)
            {
                sb.AppendLine($"- {e.FullName} | department: {e.Department} | position: {e.Position} | hired: {e.HireDate:yyyy-MM-dd}");
            }

            sb.AppendLine();
            sb.AppendLine($"INVENTORY ({inventory.Count} shown):");
            foreach (var i in inventory)
            {
                sb.AppendLine($"- {i.Name} | sku: {i.Sku} | quantity: {i.Quantity} | category: {i.Category} | location: {i.Location}");
            }

            return sb.ToString();
        }
    }
}
