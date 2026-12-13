namespace AssetManager.Api.Services
{
    public interface IActivityLogger
    {
        Task LogAsync(string userName, string action, string entityType, string entityName);
    }
}
