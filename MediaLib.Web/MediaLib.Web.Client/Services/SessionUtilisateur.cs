using MediaLib.Shared.Dtos;

namespace MediaLib.Web.Client.Services;

public sealed class SessionUtilisateur : IDisposable
{
    private string? accessToken;
    private string? refreshToken;
    private CancellationTokenSource? attenteExpiration;

    public DateTimeOffset? ExpirationUtc { get; private set; }

    public string? AccessToken => SessionValide ? accessToken : null;
    public string? RefreshToken => SessionValide ? refreshToken : null;

    public event Action? EtatModifie;

    private bool SessionValide =>
        ExpirationUtc is { } expiration && expiration > DateTimeOffset.UtcNow;

    public void Ouvrir(ConnexionReponse reponse)
    {
        ArreterAttente();

        accessToken = reponse.AccessToken;
        refreshToken = reponse.RefreshToken;

        var duree = TimeSpan.FromSeconds(reponse.ExpiresIn);
        ExpirationUtc = DateTimeOffset.UtcNow.Add(duree);

        var attente = new CancellationTokenSource();
        attenteExpiration = attente;

        _ = FermerApresExpirationAsync(duree, attente);

        EtatModifie?.Invoke();
    }

    public void Fermer()
    {
        ArreterAttente();

        accessToken = null;
        refreshToken = null;
        ExpirationUtc = null;

        EtatModifie?.Invoke();
    }

    private async Task FermerApresExpirationAsync(
        TimeSpan duree, CancellationTokenSource attente)
    {
        try
        {
            await Task.Delay(duree, attente.Token);

            // Une ancienne attente ne doit pas fermer une nouvelle session.
            if (ReferenceEquals(attenteExpiration, attente))
            {
                attenteExpiration = null;
                Fermer();
            }
        }
        catch (OperationCanceledException) when (attente.IsCancellationRequested)
        {
            // La session a été fermée ou remplacée avant son expiration.
        }
        finally
        {
            attente.Dispose();
        }
    }

    private void ArreterAttente()
    {
        var ancienneAttente = attenteExpiration;
        attenteExpiration = null;
        ancienneAttente?.Cancel();
    }

    public void Dispose() => ArreterAttente();
}