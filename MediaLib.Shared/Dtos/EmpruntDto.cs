namespace MediaLib.Shared.Dtos;

public record EmpruntDto(
    int Id,
    int LivreId,
    DateTime DateEmprunt,
    DateTime DateRetourPrevue,
    DateTime? DateRetourEffective);