using System.ComponentModel.DataAnnotations;

namespace BankApi.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = default!;

        [Required, EmailAddress, StringLength(160)]
        public string Email { get; set; } = default!;

        [StringLength(200)]
        public string? Address { get; set; }

        [Phone, StringLength(40)]
        public string? Phone { get; set; }

        /// <summary>Base64 string or URL. Keep it simple per assignment.</summary>
        public string? Picture { get; set; }

        /// <summary>PBKDF2 hash stored as: {iterations}.{saltBase64}.{hashBase64}</summary>
        [Required]
        public string PasswordHash { get; set; } = default!;
    }
}
