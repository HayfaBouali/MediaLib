using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class InscriptionRequest
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required(ErrorMessage = "L’adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L’adresse e-mail est invalide.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [StringLength(128, MinimumLength = 8,
        ErrorMessage = "Le mot de passe doit contenir entre 8 et 128 caractères.")]
    public string MotDePasse { get; set; } = string.Empty;
}