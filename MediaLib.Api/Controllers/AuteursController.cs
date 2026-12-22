using System.ComponentModel.DataAnnotations;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/auteurs")]
public class AuteursController(MediaLibDbContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet(Name = "ListerAuteurs")]
    [EndpointSummary("Liste les auteurs du catalogue.")]
    [ProducesResponseType(typeof(List<AuteurDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AuteurDto>>> Lister(
        CancellationToken cancellationToken)
    {
        var auteurs = await db.Auteurs
            .AsNoTracking()
            .OrderBy(auteur => auteur.Nom)
            .ThenBy(auteur => auteur.Prenom)
            .ThenBy(auteur => auteur.Id)
            .Select(auteur => new AuteurDto(
                auteur.Id,
                auteur.Nom,
                auteur.Prenom,
                auteur.Biographie))
            .ToListAsync(cancellationToken);

        return Ok(auteurs);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}", Name = "ObtenirAuteur")]
    [EndpointSummary("Retourne la fiche d’un auteur.")]
    [ProducesResponseType(typeof(AuteurDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuteurDto>> Obtenir(
        [FromRoute, Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var auteur = await db.Auteurs
            .AsNoTracking()
            .Where(auteur => auteur.Id == id)
            .Select(auteur => new AuteurDto(
                auteur.Id,
                auteur.Nom,
                auteur.Prenom,
                auteur.Biographie))
            .SingleOrDefaultAsync(cancellationToken);

        if (auteur is null)
        {
            return NotFound();
        }

        return Ok(auteur);
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPost(Name = "CreerAuteur")]
    [EndpointSummary("Ajoute un auteur au catalogue.")]
    [ProducesResponseType(typeof(AuteurDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuteurDto>> Creer(
        [FromBody] AuteurRequest demande,
        CancellationToken cancellationToken)
    {
        var auteur = new Auteur
        {
            Nom = demande.Nom.Trim(),
            Prenom = demande.Prenom.Trim(),
            Biographie = demande.Biographie?.Trim() ?? string.Empty
        };

        db.Auteurs.Add(auteur);
        await db.SaveChangesAsync(cancellationToken);

        var dto = new AuteurDto(
            auteur.Id,
            auteur.Nom,
            auteur.Prenom,
            auteur.Biographie);

        return CreatedAtRoute("ObtenirAuteur", new { id = auteur.Id }, dto);
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPut("{id:int}", Name = "ModifierAuteur")]
    [EndpointSummary("Met à jour la fiche d’un auteur.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modifier(
        [FromRoute, Range(1, int.MaxValue)] int id,
        [FromBody] AuteurRequest demande,
        CancellationToken cancellationToken)
    {
        var nom = demande.Nom.Trim();
        var prenom = demande.Prenom.Trim();
        var biographie = demande.Biographie?.Trim() ?? string.Empty;

        var lignesModifiees = await db.Auteurs
            .Where(auteur => auteur.Id == id)
            .ExecuteUpdateAsync(modification => modification
                .SetProperty(auteur => auteur.Nom, nom)
                .SetProperty(auteur => auteur.Prenom, prenom)
                .SetProperty(auteur => auteur.Biographie, biographie),
                cancellationToken);

        if (lignesModifiees == 0)
        {
            return NotFound();
        }

        return NoContent();
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpDelete("{id:int}", Name = "SupprimerAuteur")]
    [EndpointSummary("Supprime un auteur qui n’est lié à aucun livre.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Supprimer(
        [FromRoute, Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var lignesSupprimees = await db.Auteurs
                .Where(auteur => auteur.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            if (lignesSupprimees == 0)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 547 }
            || ex.InnerException is SqlException { Number: 547 })
        {
            return Problem(
                title: "Cet auteur ne peut pas être supprimé car il est lié à au moins un livre.",
                statusCode: StatusCodes.Status409Conflict);
        }
    }
}