using System.Data;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/admin/utilisateurs")]
[Authorize(Policy = "EstAdmin")]
public class StatutUtilisateursAdminController(
    MediaLibDbContext db,
    UserManager<Utilisateur> userManager) : ControllerBase
{
    [HttpPut("{id}/statut", Name = "ModifierStatutUtilisateur")]
    [EndpointSummary("Active ou désactive un compte utilisateur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ModifierStatut(
        [FromRoute] string id,
        [FromBody] StatutUtilisateurRequest demande,
        CancellationToken cancellationToken)
    {
        if (demande.EstActif is not bool estActif)
        {
            ModelState.AddModelError("estActif", "Le statut est obligatoire.");
            return ValidationProblem(ModelState);
        }

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var administrateur = await userManager.GetUserAsync(User);

            if (administrateur is null
                || !administrateur.EstActif
                || !await userManager.IsInRoleAsync(administrateur, "Admin"))
            {
                return Forbid();
            }

            var utilisateur = await userManager.FindByIdAsync(id);

            if (utilisateur is null)
            {
                return NotFound();
            }

            if (!estActif
                && string.Equals(utilisateur.Id, administrateur.Id, StringComparison.Ordinal))
            {
                return Problem(
                    title: "Tu ne peux pas désactiver ton propre compte.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            if (utilisateur.EstActif != estActif)
            {
                utilisateur.EstActif = estActif;
                var modification = await userManager.UpdateAsync(utilisateur);

                if (!modification.Succeeded)
                {
                    return ProblemeModificationStatut();
                }
            }

            if (!estActif)
            {
                var maintenant = DateTime.UtcNow;

                await db.RefreshTokens
                    .Where(token => token.UtilisateurId == utilisateur.Id
                        && token.DateRevocationUtc == null)
                    .ExecuteUpdateAsync(
                        modification => modification.SetProperty(
                            token => token.DateRevocationUtc, (DateTime?)maintenant),
                        cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 1205 }
            || ex.InnerException is SqlException { Number: 1205 })
        {
            return ProblemeModificationStatut();
        }
    }

    private IActionResult ProblemeModificationStatut() =>
        Problem(
            title: "Le statut n’a pas été modifié. Recharge la liste avant de réessayer.",
            statusCode: StatusCodes.Status409Conflict);
}