using System.ComponentModel.DataAnnotations;

public record AccountCreateDto
(
    [Required, StringLength(32)] string AccountNumber,
    [Required, StringLength(100)] string HolderName,
    [Range(0, double.MaxValue)] decimal Balance
);

public record AccountUpdateDto
(
    [Required, StringLength(100)] string HolderName,
    [Range(0, double.MaxValue)] decimal Balance
);