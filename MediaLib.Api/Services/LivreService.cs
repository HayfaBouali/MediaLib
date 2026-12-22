using MediaLib.Api.Data;
using MediaLib.Api.Models;
using MediaLib.Shared.Dtos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Services;

public class LivreService(MediaLibDbContext db) : ILivreService
{
    public async Task<PageResultat<LivreListeDto>> ListerAsync(
        string? recherche,
        int? categorieId,
        string? tri,
        int page,
        int taillePage,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        taillePage = Math.Clamp(taillePage, 1, 100);

        var requete = db.Livres.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var terme = recherche.Trim();

            requete = requete.Where(livre =>
                livre.Titre.Contains(terme)
                || (livre.Auteur.Prenom + " " + livre.Auteur.Nom).Contains(terme)
                || (livre.Auteur.Nom + " " + livre.Auteur.Prenom).Contains(terme));
        }

        if (categorieId.HasValue)
        {
            requete = requete.Where(livre => livre.CategorieId == categorieId.Value);
        }

        var total = await requete.CountAsync(cancellationToken);
        var decalage = ((long)page - 1) * taillePage;

        if (decalage >= total)
        {
            return new PageResultat<LivreListeDto>(
                Array.Empty<LivreListeDto>(), page, taillePage, total);
        }

        var requeteTriee = tri?.Trim().ToLowerInvariant() switch
        {
            "titre_desc" => requete.OrderByDescending(livre => livre.Titre),
            "annee" => requete.OrderBy(livre => livre.AnneePublication),
            "annee_desc" => requete.OrderByDescending(livre => livre.AnneePublication),
            "ajout_desc" => requete.OrderByDescending(livre => livre.Id),
            _ => requete.OrderBy(livre => livre.Titre)
        };

        var livres = await requeteTriee
            .ThenBy(livre => livre.Id)
            .Skip((int)decalage)
            .Take(taillePage)
            .Select(livre => new LivreListeDto(
                livre.Id,
                livre.Titre,
                livre.Isbn,
                livre.AnneePublication,
                livre.Auteur.Prenom + " " + livre.Auteur.Nom,
                livre.Categorie.Libelle,
                livre.NombreDisponibles,
                livre.CouvertureUrl))
            .ToListAsync(cancellationToken);

        return new PageResultat<LivreListeDto>(livres, page, taillePage, total);
    }

    public Task<LivreDetailDto?> ObtenirParIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return db.Livres
            .AsNoTracking()
            .Where(livre => livre.Id == id)
            .Select(livre => new LivreDetailDto(
                livre.Id,
                livre.Titre,
                livre.Isbn,
                livre.Resume,
                livre.AnneePublication,
                livre.NombreExemplaires,
                livre.NombreDisponibles,
                livre.CouvertureUrl,
                livre.AuteurId,
                livre.Auteur.Prenom + " " + livre.Auteur.Nom,
                livre.CategorieId,
                livre.Categorie.Libelle))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ResultatCreationLivre> CreerAsync(
        LivreCreationRequest demande,
        CancellationToken cancellationToken)
    {
        var isbn = demande.Isbn.Trim().ToUpperInvariant();

        if (!EstIsbnValide(isbn))
        {
            return new(null, ErreurCreationLivre.IsbnInvalide);
        }

        if (await db.Livres.AnyAsync(livre => livre.Isbn == isbn, cancellationToken))
        {
            return new(null, ErreurCreationLivre.IsbnDejaUtilise);
        }

        var auteur = await db.Auteurs
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == demande.AuteurId, cancellationToken);

        if (auteur is null)
        {
            return new(null, ErreurCreationLivre.AuteurIntrouvable);
        }

        var categorie = await db.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == demande.CategorieId, cancellationToken);

        if (categorie is null)
        {
            return new(null, ErreurCreationLivre.CategorieIntrouvable);
        }

        var livre = new Livre
        {
            Titre = demande.Titre.Trim(),
            Isbn = isbn,
            Resume = demande.Resume.Trim(),
            AnneePublication = demande.AnneePublication,
            NombreExemplaires = demande.NombreExemplaires,
            NombreDisponibles = demande.NombreExemplaires,
            CouvertureUrl = demande.CouvertureUrl?.Trim(),
            AuteurId = auteur.Id,
            CategorieId = categorie.Id
        };

        db.Livres.Add(livre);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.Entry(livre).State = EntityState.Detached;
            return new(null, ErreurCreationLivre.IsbnDejaUtilise);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 547 })
        {
            db.Entry(livre).State = EntityState.Detached;
            return new(null, ErreurCreationLivre.ReferenceModifiee);
        }

        return new(
            new LivreDetailDto(
                livre.Id,
                livre.Titre,
                livre.Isbn,
                livre.Resume,
                livre.AnneePublication,
                livre.NombreExemplaires,
                livre.NombreDisponibles,
                livre.CouvertureUrl,
                auteur.Id,
                auteur.Prenom + " " + auteur.Nom,
                categorie.Id,
                categorie.Libelle),
            null);
    }

    public async Task<ErreurModificationLivre?> ModifierAsync(
        int id,
        LivreCreationRequest demande,
        CancellationToken cancellationToken)
    {
        var livresCibles = db.Livres.Where(livre => livre.Id == id);

        if (!await livresCibles.AnyAsync(cancellationToken))
        {
            return ErreurModificationLivre.LivreIntrouvable;
        }

        var isbn = demande.Isbn.Trim().ToUpperInvariant();

        if (!EstIsbnValide(isbn))
        {
            return ErreurModificationLivre.IsbnInvalide;
        }

        // Le livre peut conserver son propre ISBN.
        if (await db.Livres.AnyAsync(
            livre => livre.Isbn == isbn && livre.Id != id,
            cancellationToken))
        {
            return ErreurModificationLivre.IsbnDejaUtilise;
        }

        if (!await db.Auteurs.AnyAsync(
            auteur => auteur.Id == demande.AuteurId, cancellationToken))
        {
            return ErreurModificationLivre.AuteurIntrouvable;
        }

        if (!await db.Categories.AnyAsync(
            categorie => categorie.Id == demande.CategorieId, cancellationToken))
        {
            return ErreurModificationLivre.CategorieIntrouvable;
        }

        var titre = demande.Titre.Trim();
        var resume = demande.Resume.Trim();
        var couvertureUrl = demande.CouvertureUrl?.Trim();
        var nouveauTotal = demande.NombreExemplaires;

        try
        {
            var lignesModifiees = await livresCibles
                .Where(livre =>
                    livre.NombreExemplaires - livre.NombreDisponibles <= nouveauTotal)
                .ExecuteUpdateAsync(modification => modification
                    .SetProperty(livre => livre.Titre, titre)
                    .SetProperty(livre => livre.Isbn, isbn)
                    .SetProperty(livre => livre.Resume, resume)
                    .SetProperty(livre => livre.AnneePublication, demande.AnneePublication)
                    .SetProperty(livre => livre.CouvertureUrl, couvertureUrl)
                    .SetProperty(livre => livre.AuteurId, demande.AuteurId)
                    .SetProperty(livre => livre.CategorieId, demande.CategorieId)
                    .SetProperty(livre => livre.NombreDisponibles,
                        livre => nouveauTotal
                            - (livre.NombreExemplaires - livre.NombreDisponibles))
                    .SetProperty(livre => livre.NombreExemplaires, nouveauTotal),
                    cancellationToken);

            if (lignesModifiees == 1)
            {
                return null;
            }

            return await livresCibles.AnyAsync(cancellationToken)
                ? ErreurModificationLivre.StockInsuffisant
                : ErreurModificationLivre.LivreIntrouvable;
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 2601 or 2627 }
            || ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ErreurModificationLivre.IsbnDejaUtilise;
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 547 }
            || ex.InnerException is SqlException { Number: 547 })
        {
            return ErreurModificationLivre.ReferenceModifiee;
        }
    }

    public async Task<ResultatSuppressionLivre> SupprimerAsync(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            var lignesSupprimees = await db.Livres
                .Where(livre => livre.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            return lignesSupprimees == 1
                ? ResultatSuppressionLivre.Supprime
                : ResultatSuppressionLivre.Introuvable;
        }
        catch (Exception ex) when (
            ex is SqlException { Number: 547 }
            || ex.InnerException is SqlException { Number: 547 })
        {
            // La clé étrangère bloque la suppression si un emprunt référence le livre.
            return ResultatSuppressionLivre.HistoriqueExistant;
        }
    }

    private static bool EstIsbnValide(string isbn)
    {
        if (isbn.Length == 10)
        {
            var somme = 0;

            for (var i = 0; i < isbn.Length; i++)
            {
                var caractere = isbn[i];

                if (i == 9 && caractere == 'X')
                {
                    somme += 10;
                }
                else if (caractere is >= '0' and <= '9')
                {
                    somme += (caractere - '0') * (10 - i);
                }
                else
                {
                    return false;
                }
            }

            return somme % 11 == 0;
        }

        if (isbn.Length == 13
            && (isbn.StartsWith("978", StringComparison.Ordinal)
                || isbn.StartsWith("979", StringComparison.Ordinal)))
        {
            var somme = 0;

            for (var i = 0; i < isbn.Length; i++)
            {
                var caractere = isbn[i];

                if (caractere is < '0' or > '9')
                {
                    return false;
                }

                somme += (caractere - '0') * (i % 2 == 0 ? 1 : 3);
            }

            return somme % 10 == 0;
        }

        return false;
    }
}