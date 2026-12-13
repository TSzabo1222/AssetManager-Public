using System.ComponentModel.DataAnnotations;

namespace AssetManager.Api.DTOs
{
    public class EmployeeRequest
    {
        [Required, StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(200)]
        public string Email { get; set; } = string.Empty;

        [StringLength(100)]
        public string Department { get; set; } = string.Empty;

        [StringLength(100)]
        public string Position { get; set; } = string.Empty;

        public DateTime HireDate { get; set; }
    }
}
