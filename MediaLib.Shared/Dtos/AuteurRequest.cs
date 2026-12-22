using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class AuteurRequest
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le prénom ne doit pas dépasser 100 caractères.")]
    public string Prenom { get; set; } = string.Empty;

    [StringLength(4000, ErrorMessage = "La biographie ne doit pas dépasser 4 000 caractères.")]
    public string? Biographie { get; set; }
}