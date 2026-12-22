using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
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
public class UtilisateursAdminController(
    MediaLibDbContext db,
    UserManager<Utilisateur> userManager) : ControllerBase
{
    [HttpGet(Name = "ListerUtilisateursAdmin")]
    [EndpointSummary("Liste les comptes, leurs rôles et leur statut, avec pagination.")]
    [ProducesResponseType(
        typeof(PageResultat<UtilisateurAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResultat<UtilisateurAdminDto>>> Lister(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int taillePage = 20)
    {
        var administrateur = await userManager.GetUserAsync(User);

        if (administrateur is null
            || !administrateur.EstActif
            || !await userManager.IsInRoleAsync(administrateur, "Admin"))
        {
            return Forbid();
        }

        var requete = db.Users.AsNoTracking();
        var total = await requete.CountAsync(cancellationToken);
        var decalage = ((long)page - 1) * taillePage;

        if (decalage >= total)
        {
            return Ok(new PageResultat<UtilisateurAdminDto>(
                Array.Empty<UtilisateurAdminDto>(), page, taillePage, total));
        }

        var utilisateurs = await requete
            .OrderBy(utilisateur => utilisateur.Nom)
            .ThenBy(utilisateur => utilisateur.Prenom)
            .ThenBy(utilisateur => utilisateur.Id)
            .Skip((int)decalage)
            .Take(taillePage)
            .Select(utilisateur => new
            {
                utilisateur.Id,
                utilisateur.Nom,
                utilisateur.Prenom,
                utilisateur.Email,
                utilisateur.EstActif
            })
            .ToListAsync(cancellationToken);

        var ids = utilisateurs.Select(utilisateur => utilisateur.Id).ToList();

        var roles = await (
            from liaison in db.UserRoles.AsNoTracking()
            join role in db.Roles.AsNoTracking() on liaison.RoleId equals role.Id
            where ids.Contains(liaison.UserId) && role.Name != null
            orderby role.Name
            select new { liaison.UserId, Nom = role.Name! })
            .ToListAsync(cancellationToken);

        var rolesParUtilisateur = roles.ToLookup(role => role.UserId, role => role.Nom);

        var elements = utilisateurs
            .Select(utilisateur => new UtilisateurAdminDto(
                utilisateur.Id,
                utilisateur.Nom,
                utilisateur.Prenom,
                utilisateur.Email,
                utilisateur.EstActif,
                rolesParUtilisateur[utilisateur.Id].ToArray()))
            .ToList();

        return Ok(new PageResultat<UtilisateurAdminDto>(
            elements, page, taillePage, total));
    }

    [HttpPut("{id}/role", Name = "ModifierRoleUtilisateur")]
    [EndpointSummary("Remplace le rôle d’un compte par le rôle demandé.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ModifierRole(
        [FromRoute] string id,
        [FromBody] RoleModificationRequest demande,
        CancellationToken cancellationToken)
    {
        var administrateurId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(administrateurId))
        {
            return Unauthorized();
        }

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var administrateur = await userManager.FindByIdAsync(administrateurId);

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

            if (string.Equals(utilisateur.Id, administrateur.Id, StringComparison.Ordinal))
            {
                return Problem(
                    title: "Tu ne peux pas modifier le rôle de ton propre compte.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            var rolesActuels = await userManager.GetRolesAsync(utilisateur);

            if (!rolesActuels.Contains(demande.Role, StringComparer.Ordinal))
            {
                var ajout = await userManager.AddToRoleAsync(utilisateur, demande.Role);

                if (!ajout.Succeeded)
                {
                    return ProblemeModificationRole();
                }
            }

            var rolesARetirer = rolesActuels
                .Where(role => !string.Equals(role, demande.Role, StringComparison.Ordinal))
                .ToArray();

            if (rolesARetirer.Length > 0)
            {
                var retrait = await userManager.RemoveFromRolesAsync(
                    utilisateur, rolesARetirer);

                if (!retrait.Succeeded)
                {
                    return ProblemeModificationRole();
                }
            }

            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 1205 }
            || ex.InnerException is SqlException { Number: 1205 })
        {
            return ProblemeModificationRole();
        }
    }

    private IActionResult ProblemeModificationRole() =>
        Problem(
            title: "Le rôle n’a pas été modifié. Recharge la liste avant de réessayer.",
            statusCode: StatusCodes.Status409Conflict);
}