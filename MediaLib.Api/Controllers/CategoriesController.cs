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
[Route("api/categories")]
public class CategoriesController(MediaLibDbContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet(Name = "ListerCategories")]
    [EndpointSummary("Liste les catégories du catalogue.")]
    [ProducesResponseType(typeof(List<CategorieDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategorieDto>>> Lister(
        CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(categorie => categorie.Libelle)
            .ThenBy(categorie => categorie.Id)
            .Select(categorie => new CategorieDto(
                categorie.Id,
                categorie.Libelle))
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}", Name = "ObtenirCategorie")]
    [EndpointSummary("Retourne une catégorie par son identifiant.")]
    [ProducesResponseType(typeof(CategorieDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategorieDto>> Obtenir(
        [FromRoute, Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var categorie = await db.Categories
            .AsNoTracking()
            .Where(categorie => categorie.Id == id)
            .Select(categorie => new CategorieDto(
                categorie.Id,
                categorie.Libelle))
            .SingleOrDefaultAsync(cancellationToken);

        if (categorie is null)
        {
            return NotFound();
        }

        return Ok(categorie);
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPost(Name = "CreerCategorie")]
    [EndpointSummary("Ajoute une catégorie au catalogue.")]
    [ProducesResponseType(typeof(CategorieDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CategorieDto>> Creer(
        [FromBody] CategorieRequest demande,
        CancellationToken cancellationToken)
    {
        var categorie = new Categorie
        {
            Libelle = demande.Libelle.Trim()
        };

        db.Categories.Add(categorie);
        await db.SaveChangesAsync(cancellationToken);

        var dto = new CategorieDto(categorie.Id, categorie.Libelle);

        return CreatedAtRoute("ObtenirCategorie", new { id = categorie.Id }, dto);
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPut("{id:int}", Name = "ModifierCategorie")]
    [EndpointSummary("Modifie le libellé d’une catégorie.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Modifier(
        [FromRoute, Range(1, int.MaxValue)] int id,
        [FromBody] CategorieRequest demande,
        CancellationToken cancellationToken)
    {
        var libelle = demande.Libelle.Trim();

        var lignesModifiees = await db.Categories
            .Where(categorie => categorie.Id == id)
            .ExecuteUpdateAsync(
                modification => modification.SetProperty(
                    categorie => categorie.Libelle, libelle),
                cancellationToken);

        if (lignesModifiees == 0)
        {
            return NotFound();
        }

        return NoContent();
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpDelete("{id:int}", Name = "SupprimerCategorie")]
    [EndpointSummary("Supprime une catégorie qui n’est liée à aucun livre.")]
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
            var lignesSupprimees = await db.Categories
                .Where(categorie => categorie.Id == id)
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
                title: "Cette catégorie ne peut pas être supprimée car elle est liée à au moins un livre.",
                statusCode: StatusCodes.Status409Conflict);
        }
    }
}