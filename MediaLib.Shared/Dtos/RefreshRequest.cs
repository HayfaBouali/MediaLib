using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class RefreshRequest
{
    [Required(ErrorMessage = "Le jeton de renouvellement est obligatoire.")]
    [StringLength(44, MinimumLength = 44,
        ErrorMessage = "Le format du jeton de renouvellement est invalide.")]
    public string RefreshToken { get; set; } = string.Empty;
}