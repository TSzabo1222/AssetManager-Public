using AssetManager.Api.DTOs;

namespace AssetManager.Api.Services
{
    public interface IAiAssistantService
    {
        /// <summary>
        /// Answers a natural-language question about the current assets, employees and
        /// inventory by giving a chat-capable AI model a snapshot of the data together
        /// with the conversation so far.
        /// </summary>
        Task<string> AskAsync(string message, List<AiChatMessageDto> history, CancellationToken cancellationToken);
    }
}
