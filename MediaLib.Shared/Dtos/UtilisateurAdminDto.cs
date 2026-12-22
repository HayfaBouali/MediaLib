namespace MediaLib.Shared.Dtos;

public record UtilisateurAdminDto(
    string Id,
    string Nom,
    string Prenom,
    string? Email,
    bool EstActif,
    IReadOnlyList<string> Roles);