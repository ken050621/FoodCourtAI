using System.ComponentModel.DataAnnotations;

namespace FoodCourt.WebAPI.DTOs
{
    public class ResetPasswordRequest
    {
        [Required]
        public required string Token { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public required string NewPassword { get; set; }
    }
}
