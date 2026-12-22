using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class LivreCreationRequest
{
    [Required(ErrorMessage = "Le titre est obligatoire.")]
    [StringLength(200)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "L’ISBN est obligatoire.")]
    [RegularExpression(
        @"^(?:[0-9]{9}[0-9Xx]|[0-9]{13})$",
        ErrorMessage = "Saisis un ISBN-10 ou ISBN-13 sans espaces ni tirets.")]
    public string Isbn { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le résumé est obligatoire.")]
    [StringLength(4000)]
    public string Resume { get; set; } = string.Empty;

    [Range(1, 9999, ErrorMessage = "L’année de publication est invalide.")]
    public int AnneePublication { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Il faut au moins un exemplaire.")]
    public int NombreExemplaires { get; set; }

    [StringLength(2048)]
    [Url(ErrorMessage = "L’adresse de la couverture est invalide.")]
    public string? CouvertureUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisis un auteur.")]
    public int AuteurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisis une catégorie.")]
    public int CategorieId { get; set; }
}