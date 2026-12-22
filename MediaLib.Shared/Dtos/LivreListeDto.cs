namespace MediaLib.Shared.Dtos;

public record LivreListeDto(
    int Id,
    string Titre,
    string Isbn,
    int AnneePublication,
    string Auteur,
    string Categorie,
    int NombreDisponibles,
    string? CouvertureUrl);