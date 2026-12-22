using System.Data;
using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public class EmpruntService(MediaLibDbContext db) : IEmpruntService
{
    public async Task<ResultatCreationEmprunt> CreerAsync(
        string utilisateurId,
        int livreId,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var empruntsActifs = await db.Emprunts.CountAsync(
                emprunt => emprunt.UtilisateurId == utilisateurId
                    && emprunt.DateRetourEffective == null,
                cancellationToken);

            if (empruntsActifs >= 5)
            {
                return new(null, ErreurCreationEmprunt.LimiteAtteinte);
            }

            var livresCibles = db.Livres.Where(livre => livre.Id == livreId);

            var lignesModifiees = await livresCibles
                .Where(livre => livre.NombreDisponibles > 0)
                .ExecuteUpdateAsync(modification => modification
                    .SetProperty(
                        livre => livre.NombreDisponibles,
                        livre => livre.NombreDisponibles - 1),
                    cancellationToken);

            if (lignesModifiees == 0)
            {
                var livreExiste = await livresCibles.AnyAsync(cancellationToken);

                return new(null, livreExiste
                    ? ErreurCreationEmprunt.AucunExemplaireDisponible
                    : ErreurCreationEmprunt.LivreIntrouvable);
            }

            var maintenant = DateTime.UtcNow;
            var emprunt = new Emprunt
            {
                LivreId = livreId,
                UtilisateurId = utilisateurId,
                DateEmprunt = maintenant,
                DateRetourPrevue = maintenant.AddDays(21)
            };

            db.Emprunts.Add(emprunt);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new(new EmpruntDto(
                emprunt.Id,
                emprunt.LivreId,
                emprunt.DateEmprunt,
                emprunt.DateRetourPrevue,
                emprunt.DateRetourEffective), null);
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 1205 }
            || ex.InnerException is SqlException { Number: 1205 })
        {
            return new(null, ErreurCreationEmprunt.ConflitConcurrent);
        }
    }

    public Task<List<EmpruntDto>> ListerPourUtilisateurAsync(
        string utilisateurId,
        CancellationToken cancellationToken)
    {
        return db.Emprunts
            .AsNoTracking()
            .Where(emprunt => emprunt.UtilisateurId == utilisateurId)
            .OrderByDescending(emprunt => emprunt.DateEmprunt)
            .ThenByDescending(emprunt => emprunt.Id)
            .Select(emprunt => new EmpruntDto(
                emprunt.Id,
                emprunt.LivreId,
                emprunt.DateEmprunt,
                emprunt.DateRetourPrevue,
                emprunt.DateRetourEffective))
            .ToListAsync(cancellationToken);
    }

    public async Task<ResultatRetourEmprunt> EnregistrerRetourAsync(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await db.Database
                .BeginTransactionAsync(cancellationToken);

            var empruntsCibles = db.Emprunts.Where(emprunt => emprunt.Id == id);
            var maintenant = DateTime.UtcNow;

            // Seul un emprunt qui n’a pas encore été rendu peut être modifié.
            var retoursEnregistres = await empruntsCibles
                .Where(emprunt => emprunt.DateRetourEffective == null)
                .ExecuteUpdateAsync(modification => modification
                    .SetProperty(
                        emprunt => emprunt.DateRetourEffective,
                        (DateTime?)maintenant),
                    cancellationToken);

            if (retoursEnregistres == 0)
            {
                return await empruntsCibles.AnyAsync(cancellationToken)
                    ? ResultatRetourEmprunt.DejaRendu
                    : ResultatRetourEmprunt.EmpruntIntrouvable;
            }

            var livreId = await empruntsCibles
                .Select(emprunt => emprunt.LivreId)
                .SingleAsync(cancellationToken);

            var stocksModifies = await db.Livres
                .Where(livre => livre.Id == livreId
                    && livre.NombreDisponibles < livre.NombreExemplaires)
                .ExecuteUpdateAsync(modification => modification
                    .SetProperty(
                        livre => livre.NombreDisponibles,
                        livre => livre.NombreDisponibles + 1),
                    cancellationToken);

            if (stocksModifies != 1)
            {
                // Sans validation de la transaction, la date de retour est annulée.
                return ResultatRetourEmprunt.StockIncoherent;
            }

            await transaction.CommitAsync(cancellationToken);

            return ResultatRetourEmprunt.RetourEnregistre;
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 1205 }
            || ex.InnerException is SqlException { Number: 1205 })
        {
            return ResultatRetourEmprunt.ConflitConcurrent;
        }
    }
}