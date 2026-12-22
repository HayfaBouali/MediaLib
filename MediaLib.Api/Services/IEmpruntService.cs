using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Services;

public enum ErreurCreationEmprunt
{
    LivreIntrouvable,
    AucunExemplaireDisponible,
    LimiteAtteinte,
    ConflitConcurrent
}

public record ResultatCreationEmprunt(
    EmpruntDto? Emprunt,
    ErreurCreationEmprunt? Erreur);

public enum ResultatRetourEmprunt
{
    RetourEnregistre,
    EmpruntIntrouvable,
    DejaRendu,
    StockIncoherent,
    ConflitConcurrent
}

public interface IEmpruntService
{
    Task<ResultatCreationEmprunt> CreerAsync(
        string utilisateurId,
        int livreId,
        CancellationToken cancellationToken);

    Task<List<EmpruntDto>> ListerPourUtilisateurAsync(
        string utilisateurId,
        CancellationToken cancellationToken);

    Task<ResultatRetourEmprunt> EnregistrerRetourAsync(
        int id,
        CancellationToken cancellationToken);
}