using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/auth/moi")]
[Authorize]
public class ProfilController(UserManager<Utilisateur> userManager) : ControllerBase
{
    [HttpPut(Name = "ModifierMonProfil")]
    [EndpointSummary("Modifie le nom et le prénom de l’utilisateur connecté.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Modifier(
        [FromBody] ProfilModificationRequest demande)
    {
        var utilisateur = await userManager.GetUserAsync(User);

        if (utilisateur is null)
        {
            return Unauthorized();
        }

        utilisateur.Nom = demande.Nom.Trim();
        utilisateur.Prenom = demande.Prenom.Trim();

        var resultat = await userManager.UpdateAsync(utilisateur);

        if (resultat.Succeeded)
        {
            return NoContent();
        }

        if (resultat.Errors.Any(erreur =>
            erreur.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            return Problem(
                title: "Le profil a changé entre-temps. Recharge-le avant de réessayer.",
                statusCode: StatusCodes.Status409Conflict);
        }

        foreach (var erreur in resultat.Errors)
        {
            ModelState.AddModelError("Profil", erreur.Description);
        }

        return ValidationProblem(ModelState);
    }
}