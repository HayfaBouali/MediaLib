namespace MediaLib.Api.Models;

public class RefreshToken
{
    public int Id { get; set; }

    public string Empreinte { get; set; } = string.Empty;

    public string UtilisateurId { get; set; } = string.Empty;
    public Utilisateur Utilisateur { get; set; } = null!;

    public DateTime DateExpirationUtc { get; set; }
    public DateTime? DateRevocationUtc { get; set; }
}