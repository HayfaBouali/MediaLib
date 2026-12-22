using System.ComponentModel.DataAnnotations;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/livres")]
public class LivresController(ILivreService livreService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet(Name = "ListerLivres")]
    [EndpointSummary("Liste les livres avec recherche, filtre, tri et pagination.")]
    [ProducesResponseType(typeof(PageResultat<LivreListeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PageResultat<LivreListeDto>>> Lister(
        CancellationToken cancellationToken,
        [FromQuery, StringLength(100)] string? recherche = null,
        [FromQuery, Range(1, int.MaxValue)] int? categorieId = null,
        [FromQuery, StringLength(20)] string? tri = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int taillePage = 10)
    {
        var resultat = await livreService.ListerAsync(
            recherche, categorieId, tri, page, taillePage, cancellationToken);

        return Ok(resultat);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}", Name = "ObtenirLivre")]
    [EndpointSummary("Retourne la fiche détaillée d’un livre.")]
    [ProducesResponseType(typeof(LivreDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LivreDetailDto>> Obtenir(
        [FromRoute, Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var livre = await livreService.ObtenirParIdAsync(id, cancellationToken);

        if (livre is null)
        {
            return NotFound();
        }

        return Ok(livre);
    }
    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPost(Name = "CreerLivre")]
    [EndpointSummary("Ajoute un livre au catalogue.")]
    [ProducesResponseType(typeof(LivreDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LivreDetailDto>> Creer(
    [FromBody] LivreCreationRequest demande,
    CancellationToken cancellationToken)
    {
        var resultat = await livreService.CreerAsync(demande, cancellationToken);

        if (resultat.Livre is { } livre)
        {
            return CreatedAtRoute("ObtenirLivre", new { id = livre.Id }, livre);
        }

        switch (resultat.Erreur)
        {
            case ErreurCreationLivre.IsbnInvalide:
                ModelState.AddModelError("isbn", "La clé de contrôle de l’ISBN est invalide.");
                return ValidationProblem(ModelState);

            case ErreurCreationLivre.AuteurIntrouvable:
                ModelState.AddModelError("auteurId", "L’auteur sélectionné n’existe pas.");
                return ValidationProblem(ModelState);

            case ErreurCreationLivre.CategorieIntrouvable:
                ModelState.AddModelError("categorieId", "La catégorie sélectionnée n’existe pas.");
                return ValidationProblem(ModelState);

            case ErreurCreationLivre.IsbnDejaUtilise:
                return Problem(
                    title: "Un livre utilise déjà cet ISBN.",
                    statusCode: StatusCodes.Status409Conflict);

            case ErreurCreationLivre.ReferenceModifiee:
                return Problem(
                    title: "L’auteur ou la catégorie n’est plus disponible.",
                    statusCode: StatusCodes.Status409Conflict);

            default:
                return Problem(title: "Impossible de créer le livre.");
        }
    }
    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPut("{id:int}", Name = "ModifierLivre")]
    [EndpointSummary("Modifie un livre en préservant les exemplaires empruntés.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Modifier(
    [FromRoute, Range(1, int.MaxValue)] int id,
    [FromBody] LivreCreationRequest demande,
    CancellationToken cancellationToken)
    {
        var erreur = await livreService.ModifierAsync(id, demande, cancellationToken);

        switch (erreur)
        {
            case null:
                return NoContent();

            case ErreurModificationLivre.LivreIntrouvable:
                return NotFound();

            case ErreurModificationLivre.IsbnInvalide:
                ModelState.AddModelError("isbn", "La clé de contrôle de l’ISBN est invalide.");
                return ValidationProblem(ModelState);

            case ErreurModificationLivre.AuteurIntrouvable:
                ModelState.AddModelError("auteurId", "L’auteur sélectionné n’existe pas.");
                return ValidationProblem(ModelState);

            case ErreurModificationLivre.CategorieIntrouvable:
                ModelState.AddModelError("categorieId", "La catégorie sélectionnée n’existe pas.");
                return ValidationProblem(ModelState);

            case ErreurModificationLivre.IsbnDejaUtilise:
                return Problem(
                    title: "Un autre livre utilise déjà cet ISBN.",
                    statusCode: StatusCodes.Status409Conflict);

            case ErreurModificationLivre.StockInsuffisant:
                return Problem(
                    title: "Le stock total ne peut pas être inférieur au nombre d’exemplaires empruntés.",
                    statusCode: StatusCodes.Status409Conflict);

            case ErreurModificationLivre.ReferenceModifiee:
                return Problem(
                    title: "L’auteur ou la catégorie n’est plus disponible.",
                    statusCode: StatusCodes.Status409Conflict);

            default:
                return Problem(title: "Impossible de modifier le livre.");
        }
    }
}