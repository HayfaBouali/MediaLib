namespace MediaLib.Api.Models;

public class Livre
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public string Resume { get; set; } = string.Empty;
    public int AnneePublication { get; set; }
    public int NombreExemplaires { get; set; }
    public int NombreDisponibles { get; set; }
    public string? CouvertureUrl { get; set; }

    public int AuteurId { get; set; }
    public Auteur Auteur { get; set; } = null!;

    public int CategorieId { get; set; }
    public Categorie Categorie { get; set; } = null!;
}