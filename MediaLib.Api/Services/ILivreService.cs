using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Services;

public interface ILivreService
{
    Task<PageResultat<LivreListeDto>> ListerAsync(
        string? recherche,
        int? categorieId,
        string? tri,
        int page,
        int taillePage,
        CancellationToken cancellationToken);

    Task<LivreDetailDto?> ObtenirParIdAsync(
        int id,
        CancellationToken cancellationToken);
    Task<ResultatCreationLivre> CreerAsync(
        LivreCreationRequest demande,
        CancellationToken cancellationToken);
    Task<ErreurModificationLivre?> ModifierAsync(
        int id,
        LivreCreationRequest demande,
        CancellationToken cancellationToken);
    Task<ResultatSuppressionLivre> SupprimerAsync(
        int id,
        CancellationToken cancellationToken);
}
