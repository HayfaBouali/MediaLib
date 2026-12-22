namespace MediaLib.Shared.Dtos;

public record PageResultat<T>(
    IReadOnlyList<T> Elements,
    int Page,
    int TaillePage,
    int TotalElements);