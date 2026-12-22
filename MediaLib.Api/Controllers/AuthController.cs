using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<Utilisateur> userManager,
    MediaLibDbContext db,
    SignInManager<Utilisateur> signInManager,
    SymmetricSecurityKey cleJwt) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("AuthParIp")]
    [HttpPost("inscription", Name = "Inscription")]
    [EndpointSummary("Crée un compte avec le rôle Membre.")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Inscription(
        InscriptionRequest demande,
        CancellationToken cancellationToken)
    {
        var email = demande.Email.Trim();
        var utilisateur = new Utilisateur
        {
            UserName = email,
            Email = email,
            Nom = demande.Nom.Trim(),
            Prenom = demande.Prenom.Trim()
        };

        await using var transaction = await db.Database
            .BeginTransactionAsync(cancellationToken);

        var creation = await userManager.CreateAsync(utilisateur, demande.MotDePasse);

        if (!creation.Succeeded)
        {
            foreach (var erreur in creation.Errors)
            {
                ModelState.AddModelError("Inscription", erreur.Description);
            }

            return ValidationProblem(ModelState);
        }

        var attribution = await userManager.AddToRoleAsync(utilisateur, "Membre");

        if (!attribution.Succeeded)
        {
            return Problem(
                title: "Impossible de finaliser l’inscription.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        await transaction.CommitAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new
        {
            utilisateur.Id,
            utilisateur.Email
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthParIp")]
    [HttpPost("connexion", Name = "Connexion")]
    [EndpointSummary("Vérifie les identifiants et émet les jetons.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Connexion(
        ConnexionRequest demande,
        CancellationToken cancellationToken)
    {
        var utilisateur = await userManager.FindByEmailAsync(demande.Email.Trim());

        if (utilisateur is null || !utilisateur.EstActif)
        {
            return Unauthorized(new { message = "Identifiants invalides." });
        }

        var resultat = await signInManager.CheckPasswordSignInAsync(
            utilisateur, demande.MotDePasse, lockoutOnFailure: true);

        if (!resultat.Succeeded)
        {
            return Unauthorized(new { message = "Identifiants invalides." });
        }

        var maintenant = DateTime.UtcNow;
        var jetons = await PreparerJetonsAsync(
            utilisateur, maintenant, maintenant.AddDays(7));

        await db.SaveChangesAsync(cancellationToken);

        return RepondreAvecJetons(jetons);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AuthParIp")]
    [HttpPost("refresh", Name = "RenouvelerJetons")]
    [EndpointSummary("Remplace le refresh token et émet un nouveau JWT.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Renouveler(
        RefreshRequest demande,
        CancellationToken cancellationToken)
    {
        var octets = new byte[32];

        if (!Convert.TryFromBase64String(demande.RefreshToken, octets, out var longueur)
            || longueur != octets.Length
            || Convert.ToBase64String(octets) != demande.RefreshToken)
        {
            return RefreshInvalide();
        }

        var empreinte = CalculerEmpreinte(octets);

        var ancien = await db.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(
                token => token.Empreinte == empreinte,
                cancellationToken);

        if (ancien is null || ancien.DateRevocationUtc is not null
            || ancien.DateExpirationUtc <= DateTime.UtcNow)
        {
            return RefreshInvalide();
        }

        var utilisateur = await userManager.FindByIdAsync(ancien.UtilisateurId);

        if (utilisateur is null
            || !utilisateur.EstActif
            || !await signInManager.CanSignInAsync(utilisateur)
            || (userManager.SupportsUserLockout
                && await userManager.IsLockedOutAsync(utilisateur)))
        {
            return RefreshInvalide();
        }

        await using var transaction = await db.Database
            .BeginTransactionAsync(cancellationToken);

        var maintenant = DateTime.UtcNow;

        // Une seule requête peut consommer un refresh token encore actif.
        var lignesModifiees = await db.RefreshTokens
            .Where(token => token.Id == ancien.Id
                && token.DateRevocationUtc == null
                && token.DateExpirationUtc > maintenant)
            .ExecuteUpdateAsync(
                modification => modification.SetProperty(
                    token => token.DateRevocationUtc, (DateTime?)maintenant),
                cancellationToken);

        if (lignesModifiees != 1)
        {
            return RefreshInvalide();
        }

        // Le nouveau refresh token conserve la date d’expiration initiale.
        var jetons = await PreparerJetonsAsync(
            utilisateur, maintenant, ancien.DateExpirationUtc);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RepondreAvecJetons(jetons);
    }

    [AllowAnonymous]
    [HttpPost("deconnexion", Name = "Deconnexion")]
    [EndpointSummary("Révoque le refresh token de la session.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Deconnexion(
        RefreshRequest demande,
        CancellationToken cancellationToken)
    {
        var octets = new byte[32];

        if (!Convert.TryFromBase64String(demande.RefreshToken, octets, out var longueur)
            || longueur != octets.Length
            || Convert.ToBase64String(octets) != demande.RefreshToken)
        {
            return NoContent();
        }

        var empreinte = CalculerEmpreinte(octets);
        var maintenant = DateTime.UtcNow;

        await db.RefreshTokens
            .Where(token => token.Empreinte == empreinte
                && token.DateRevocationUtc == null)
            .ExecuteUpdateAsync(
                modification => modification.SetProperty(
                    token => token.DateRevocationUtc, (DateTime?)maintenant),
                cancellationToken);

        return NoContent();
    }

    [Authorize]
    [HttpGet("moi", Name = "ProfilMoi")]
    [EndpointSummary("Retourne le profil de l’utilisateur connecté.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Moi()
    {
        var utilisateur = await userManager.GetUserAsync(User);

        if (utilisateur is null)
        {
            return Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(utilisateur);

        return Ok(new
        {
            utilisateur.Id,
            utilisateur.Email,
            utilisateur.Nom,
            utilisateur.Prenom,
            Roles = roles
        });
    }

    private async Task<(string AccessToken, string RefreshToken)> PreparerJetonsAsync(
        Utilisateur utilisateur,
        DateTime maintenant,
        DateTime expirationRefresh)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in await userManager.GetRolesAsync(utilisateur))
        {
            claims.Add(new Claim("role", role));
        }

        var jeton = new JwtSecurityToken(
            issuer: "MediaLib.Api",
            audience: "MediaLib.Web",
            claims: claims,
            notBefore: maintenant,
            expires: maintenant.AddMinutes(15),
            signingCredentials: new SigningCredentials(
                cleJwt, SecurityAlgorithms.HmacSha256));

        var octets = RandomNumberGenerator.GetBytes(32);

        db.RefreshTokens.Add(new RefreshToken
        {
            Empreinte = CalculerEmpreinte(octets),
            UtilisateurId = utilisateur.Id,
            DateExpirationUtc = expirationRefresh
        });

        return (
            new JwtSecurityTokenHandler().WriteToken(jeton),
            Convert.ToBase64String(octets));
    }

    private static string CalculerEmpreinte(byte[] octets) =>
        Convert.ToHexString(SHA256.HashData(octets));

    private IActionResult RepondreAvecJetons(
        (string AccessToken, string RefreshToken) jetons)
    {
        Response.Headers["Cache-Control"] = "no-store";

        return Ok(new
        {
            accessToken = jetons.AccessToken,
            tokenType = "Bearer",
            expiresIn = 900,
            refreshToken = jetons.RefreshToken
        });
    }

    private IActionResult RefreshInvalide() =>
        Unauthorized(new { message = "Jeton de renouvellement invalide ou expiré." });
}