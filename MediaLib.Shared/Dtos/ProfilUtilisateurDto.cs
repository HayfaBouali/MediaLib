namespace MediaLib.Shared.Dtos;

public record ProfilUtilisateurDto(
    string Id,
    string? Email,
    string Nom,
    string Prenom,
    IReadOnlyList<string> Roles);