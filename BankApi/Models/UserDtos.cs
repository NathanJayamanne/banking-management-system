using System.ComponentModel.DataAnnotations;

namespace BankApi.Models
{
    public record UserCreateDto(
        [Required, StringLength(80)] string Name,
        [Required, EmailAddress, StringLength(160)] string Email,
        [StringLength(200)] string? Address,
        [Phone, StringLength(40)] string? Phone,
        string? Picture,
        [Required, StringLength(128, MinimumLength = 6)] string Password
    );

    public record UserUpdateDto(
        [Required, StringLength(80)] string Name,
        [EmailAddress, StringLength(160)] string? Email,
        [StringLength(200)] string? Address,
        [Phone, StringLength(40)] string? Phone,
        string? Picture,
        [StringLength(128, MinimumLength = 6)] string? NewPassword
    );

    public record UserDto(
        int Id, string Name, string Email, string? Address, string? Phone, string? Picture
    );


    public class ResetPasswordDto
    {
        [Required, StringLength(128, MinimumLength = 6)]
        public string NewPassword { get; set; } = "";
    }

}
