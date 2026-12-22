using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class CategorieRequest
{
    [Required(ErrorMessage = "Le libellé est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le libellé ne doit pas dépasser 100 caractères.")]
    public string Libelle { get; set; } = string.Empty;
}