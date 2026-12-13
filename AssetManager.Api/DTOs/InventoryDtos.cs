using System.ComponentModel.DataAnnotations;

namespace AssetManager.Api.DTOs
{
    public class InventoryItemRequest
    {
        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Sku { get; set; } = string.Empty;

        [Range(0, 1_000_000)]
        public int Quantity { get; set; }

        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        public string Location { get; set; } = string.Empty;
    }

    public class AdjustRequest
    {
        [Range(-1_000_000, 1_000_000)]
        public int Amount { get; set; }
    }
}
