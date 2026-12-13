using AssetManager.Api.DTOs;
using AssetManager.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AssetManager.Api.Controllers
{
    public class AiController : ApiControllerBase
    {
        private readonly IAiAssistantService _aiAssistantService;

        public AiController(IAiAssistantService aiAssistantService)
        {
            _aiAssistantService = aiAssistantService;
        }

        [HttpPost("ask")]
        public async Task<ActionResult<AiAskResponse>> Ask(AiAskRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest("Message is required.");

            var reply = await _aiAssistantService.AskAsync(request.Message, request.History ?? new List<AiChatMessageDto>(), cancellationToken);
            return Ok(new AiAskResponse { Reply = reply });
        }
    }
}
