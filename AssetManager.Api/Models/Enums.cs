namespace AssetManager.Api.Models
{
    public enum AssetStatus
    {
        InStock,
        Assigned,
        Retired,
        Repair
    }

    public enum UserRole
    {
        Admin,
        Manager,
        Employee
    }
}