namespace MediaLib.Shared.Dtos;

public record LivreDetailDto(
    int Id,
    string Titre,
    string Isbn,
    string Resume,
    int AnneePublication,
    int NombreExemplaires,
    int NombreDisponibles,
    string? CouvertureUrl,
    int AuteurId,
    string Auteur,
    int CategorieId,
    string Categorie);