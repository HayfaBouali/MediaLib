namespace MediaLib.Shared.Dtos;

public record EmpruntSuiviDto(
    int Id,
    int LivreId,
    string TitreLivre,
    string NomEmprunteur,
    string PrenomEmprunteur,
    DateTime DateEmprunt,
    DateTime DateRetourPrevue,
    DateTime? DateRetourEffective,
    bool EnRetard);