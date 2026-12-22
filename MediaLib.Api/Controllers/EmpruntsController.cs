using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/emprunts")]
public class EmpruntsController(IEmpruntService empruntService) : ControllerBase
{
    [Authorize(Policy = "PeutEmprunter")]
    [HttpPost(Name = "CreerEmprunt")]
    [EndpointSummary("Emprunte un exemplaire pour l’utilisateur connecté.")]
    [ProducesResponseType(typeof(EmpruntDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmpruntDto>> Creer(
        [FromBody] EmpruntCreationRequest demande,
        CancellationToken cancellationToken)
    {
        var utilisateurId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return Unauthorized();
        }

        var resultat = await empruntService.CreerAsync(
            utilisateurId, demande.LivreId, cancellationToken);

        if (resultat.Emprunt is { } emprunt)
        {
            return StatusCode(StatusCodes.Status201Created, emprunt);
        }

        return resultat.Erreur switch
        {
            ErreurCreationEmprunt.LivreIntrouvable => NotFound(),

            ErreurCreationEmprunt.AucunExemplaireDisponible => Problem(
                title: "Aucun exemplaire de ce livre n’est disponible.",
                statusCode: StatusCodes.Status409Conflict),

            ErreurCreationEmprunt.LimiteAtteinte => Problem(
                title: "Tu as déjà cinq emprunts en cours.",
                statusCode: StatusCodes.Status409Conflict),

            ErreurCreationEmprunt.ConflitConcurrent => Problem(
                title: "Une autre opération est en cours. Réessaie.",
                statusCode: StatusCodes.Status409Conflict),

            _ => Problem(title: "Impossible de créer l’emprunt.")
        };
    }

    [Authorize(Policy = "PeutEmprunter")]
    [HttpGet("moi", Name = "ListerMesEmprunts")]
    [EndpointSummary("Liste les emprunts en cours et passés de l’utilisateur connecté.")]
    [ProducesResponseType(typeof(List<EmpruntDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<EmpruntDto>>> Moi(
        CancellationToken cancellationToken)
    {
        var utilisateurId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return Unauthorized();
        }

        var emprunts = await empruntService.ListerPourUtilisateurAsync(
            utilisateurId, cancellationToken);

        return Ok(emprunts);
    }

    [Authorize(Policy = "PeutGererCatalogue")]
    [HttpPost("{id:int}/retour", Name = "EnregistrerRetourEmprunt")]
    [EndpointSummary("Enregistre le retour d’un emprunt et remet l’exemplaire en stock.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Retour(
        [FromRoute, Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var resultat = await empruntService.EnregistrerRetourAsync(id, cancellationToken);

        return resultat switch
        {
            ResultatRetourEmprunt.RetourEnregistre => NoContent(),

            ResultatRetourEmprunt.EmpruntIntrouvable => NotFound(),

            ResultatRetourEmprunt.DejaRendu => Problem(
                title: "Cet emprunt a déjà été rendu.",
                statusCode: StatusCodes.Status409Conflict),

            ResultatRetourEmprunt.StockIncoherent => Problem(
                title: "Le retour n’a pas été enregistré car le stock est incohérent.",
                statusCode: StatusCodes.Status409Conflict),

            ResultatRetourEmprunt.ConflitConcurrent => Problem(
                title: "Une autre opération est en cours. Réessaie.",
                statusCode: StatusCodes.Status409Conflict),

            _ => Problem(title: "Impossible d’enregistrer le retour.")
        };
    }
}