namespace AssetManager.Api.Models
{
    public class Asset
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public AssetStatus Status { get; set; } = AssetStatus.InStock;

        public int? AssignedToEmployeeId { get; set; }
        public Employee? AssignedToEmployee { get; set; }
    }
}