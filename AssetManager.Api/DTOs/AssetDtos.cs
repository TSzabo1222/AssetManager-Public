using System.ComponentModel.DataAnnotations;

namespace AssetManager.Api.DTOs
{
    public class AssetRequest
    {
        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Type { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string SerialNumber { get; set; } = string.Empty;

        public DateTime PurchaseDate { get; set; }
    }

    public class AssignRequest
    {
        [Range(1, int.MaxValue)]
        public int EmployeeId { get; set; }
    }
}
