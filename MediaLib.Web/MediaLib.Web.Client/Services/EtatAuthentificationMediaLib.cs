using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Client.Services;

public sealed class EtatAuthentificationMediaLib
    : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonyme =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly SessionUtilisateur session;
    private readonly HttpClient api;

    public EtatAuthentificationMediaLib(SessionUtilisateur session, HttpClient api)
    {
        this.session = session;
        this.api = api;

        session.EtatModifie += SignalerChangement;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var jeton = session.AccessToken;

        if (string.IsNullOrWhiteSpace(jeton)
            || session.ExpirationUtc is not { } expiration
            || expiration <= DateTimeOffset.UtcNow)
        {
            return Anonyme;
        }

        try
        {
            using var requete = new HttpRequestMessage(HttpMethod.Get, "api/auth/moi");
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);

            using var reponse = await api.SendAsync(requete);

            if (!reponse.IsSuccessStatusCode)
            {
                return Anonyme;
            }

            var profil = await reponse.Content.ReadFromJsonAsync<ProfilUtilisateurDto>();

            // La session peut avoir changé pendant l’appel HTTP.
            if (profil is null || session.AccessToken != jeton)
            {
                return Anonyme;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, profil.Id),
                new(ClaimTypes.Name, $"{profil.Prenom} {profil.Nom}".Trim())
            };

            foreach (var role in profil.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identite = new ClaimsIdentity(claims, "MediaLib");
            return new AuthenticationState(new ClaimsPrincipal(identite));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return Anonyme;
        }
    }

    private void SignalerChangement() =>
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose() =>
        session.EtatModifie -= SignalerChangement;
}