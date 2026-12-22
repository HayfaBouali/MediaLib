using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class ProfilModificationRequest
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le prénom ne doit pas dépasser 100 caractères.")]
    public string Prenom { get; set; } = string.Empty;
}