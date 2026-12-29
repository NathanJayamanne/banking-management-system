using System.ComponentModel.DataAnnotations;

namespace BankWeb.Models.Dto
{
    public class LoginDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";
        [Required, StringLength(128, MinimumLength = 6)]
        public string Password { get; set; } = "";
    }
}
