namespace AssetManager.Api.DTOs
{
    public class AiChatMessageDto
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
    }

    public class AiAskRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<AiChatMessageDto> History { get; set; } = new();
    }

    public class AiAskResponse
    {
        public string Reply { get; set; } = string.Empty;
    }
}
