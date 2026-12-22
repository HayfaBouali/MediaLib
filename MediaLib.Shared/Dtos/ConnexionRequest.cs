using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class ConnexionRequest
{
    [Required(ErrorMessage = "L’adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L’adresse e-mail est invalide.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(128)]
    public string MotDePasse { get; set; } = string.Empty;
}