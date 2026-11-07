using System.ComponentModel.DataAnnotations;

namespace FoodCourt.WebAPI.DTOs
{
    public class ForgotPasswordRequest
    {
        [Required]
        [EmailAddress]
        [StringLength(100)]
        public required string Email { get; set; }
    }
}
