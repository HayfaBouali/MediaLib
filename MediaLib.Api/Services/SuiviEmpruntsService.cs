using MediaLib.Api.Data;
using MediaLib.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public class SuiviEmpruntsService(MediaLibDbContext db)
{
    public Task<List<EmpruntSuiviDto>> ListerAsync(
        bool enCours,
        bool enRetard,
        CancellationToken cancellationToken)
    {
        var maintenant = DateTime.UtcNow;
        var requete = db.Emprunts.AsNoTracking();

        if (enRetard)
        {
            requete = requete.Where(emprunt =>
                emprunt.DateRetourEffective == null
                && emprunt.DateRetourPrevue < maintenant);
        }
        else if (enCours)
        {
            requete = requete.Where(emprunt =>
                emprunt.DateRetourEffective == null);
        }

        return requete
            .OrderByDescending(emprunt => emprunt.DateEmprunt)
            .ThenByDescending(emprunt => emprunt.Id)
            .Select(emprunt => new EmpruntSuiviDto(
                emprunt.Id,
                emprunt.LivreId,
                emprunt.Livre.Titre,
                emprunt.Utilisateur.Nom,
                emprunt.Utilisateur.Prenom,
                emprunt.DateEmprunt,
                emprunt.DateRetourPrevue,
                emprunt.DateRetourEffective,
                emprunt.DateRetourEffective == null
                    && emprunt.DateRetourPrevue < maintenant))
            .ToListAsync(cancellationToken);
    }
}