using System.ComponentModel.DataAnnotations;

namespace BankWeb.Models.Dto
{
    public class UserProfileVm
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? PictureUrl { get; set; }
    }

    public class CreateUserDto
    {
        [Required, StringLength(80)] public string Name { get; set; } = "";
        [Required, EmailAddress, StringLength(160)] public string Email { get; set; } = "";
        [StringLength(200)] public string? Address { get; set; }
        [Phone] public string? Phone { get; set; }
        public string? Picture { get; set; }

        [Required, StringLength(128, MinimumLength = 6)]
        public string Password { get; set; } = "";
    }

    public class UpdateUserProfileDto
    {
        [Required, StringLength(80)] public string Name { get; set; } = "";
        [EmailAddress, StringLength(160)] public string? Email { get; set; }
        [StringLength(200)] public string? Address { get; set; }
        [Phone] public string? Phone { get; set; }
        public string? Picture { get; set; }

        [StringLength(128, MinimumLength = 6)]
        public string? NewPassword { get; set; }
    }

    public class ResetPasswordVm
    {
        [Required, StringLength(128, MinimumLength = 6)]
        public string NewPassword { get; set; } = "";
    }


}
