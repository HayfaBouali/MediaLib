using System.Security.Claims;
using MediaLib.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public class ValidationCompteJwt(MediaLibDbContext db) : JwtBearerEvents
{
    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var utilisateurId = context.Principal?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            context.Fail("Identifiant utilisateur manquant.");
            return;
        }

        var compteActif = await db.Users
            .AsNoTracking()
            .AnyAsync(
                utilisateur => utilisateur.Id == utilisateurId && utilisateur.EstActif,
                context.HttpContext.RequestAborted);

        if (!compteActif)
        {
            context.Fail("Compte indisponible.");
        }
    }
}