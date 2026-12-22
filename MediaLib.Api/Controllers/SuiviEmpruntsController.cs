using MediaLib.Api.Services;
using MediaLib.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaLib.Api.Controllers;

[ApiController]
[Route("api/emprunts")]
[Authorize(Policy = "PeutGererCatalogue")]
public class SuiviEmpruntsController(
    SuiviEmpruntsService suiviEmpruntsService) : ControllerBase
{
    [HttpGet(Name = "ListerEmpruntsPourPersonnel")]
    [EndpointSummary("Liste les emprunts avec des filtres pour le suivi du personnel.")]
    [ProducesResponseType(typeof(List<EmpruntSuiviDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<EmpruntSuiviDto>>> Lister(
        CancellationToken cancellationToken,
        [FromQuery] bool enCours = false,
        [FromQuery] bool enRetard = false)
    {
        var emprunts = await suiviEmpruntsService.ListerAsync(
            enCours, enRetard, cancellationToken);

        return Ok(emprunts);
    }
}