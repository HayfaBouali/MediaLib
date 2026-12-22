using MediaLib.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace MediaLib.Api.Data;

public static class MediaLibSeeder
{
    public static async Task AjouterCategoriesAsync(MediaLibDbContext db)
    {
        string[] libelles = { "Roman", "Science", "Histoire", "Informatique", "Jeunesse" };

        var libellesExistants = await db.Categories
            .Select(categorie => categorie.Libelle)
            .ToListAsync();

        foreach (var libelle in libelles)
        {
            if (!libellesExistants.Contains(libelle))
            {
                db.Categories.Add(new Categorie { Libelle = libelle });
            }
        }

        await db.SaveChangesAsync();
    }
    public static async Task AjouterAuteursAsync(MediaLibDbContext db)
    {
        var auteurs = new (string Nom, string Prenom)[]
        {
        ("Hugo", "Victor"),
        ("Dumas", "Alexandre"),
        ("Verne", "Jules"),
        ("Camus", "Albert"),
        ("Sand", "George"),
        ("Christie", "Agatha"),
        ("Orwell", "George"),
        ("Austen", "Jane"),
        ("Shelley", "Mary"),
        ("Djebar", "Assia")
        };

        var auteursExistants = await db.Auteurs
            .Select(auteur => new { auteur.Nom, auteur.Prenom })
            .ToListAsync();

        foreach (var (nom, prenom) in auteurs)
        {
            if (!auteursExistants.Any(a => a.Nom == nom && a.Prenom == prenom))
            {
                db.Auteurs.Add(new Auteur
                {
                    Nom = nom,
                    Prenom = prenom
                });
            }
        }

        await db.SaveChangesAsync();
    }
    public static async Task AjouterLivresAsync(MediaLibDbContext db)
    {
        var auteurIds = await db.Auteurs
            .OrderBy(auteur => auteur.Id)
            .Select(auteur => auteur.Id)
            .ToListAsync();

        var categorieIds = await db.Categories
            .OrderBy(categorie => categorie.Id)
            .Select(categorie => categorie.Id)
            .ToListAsync();

        if (auteurIds.Count == 0 || categorieIds.Count == 0)
        {
            throw new InvalidOperationException(
                "Ajoute les auteurs et les catégories avant les livres.");
        }

        var isbnExistants = (await db.Livres
            .Select(livre => livre.Isbn)
            .ToListAsync())
            .ToHashSet();

        for (int numero = 1; numero <= 30; numero++)
        {
            // 12 chiffres, suivis de la clé de contrôle ISBN-13.
            string baseIsbn = $"9780000{numero:D5}";
            int somme = 0;

            for (int i = 0; i < baseIsbn.Length; i++)
            {
                int chiffre = baseIsbn[i] - '0';
                somme += chiffre * (i % 2 == 0 ? 1 : 3);
            }

            int cle = (10 - somme % 10) % 10;
            string isbn = $"{baseIsbn}{cle}";

            if (!isbnExistants.Add(isbn))
            {
                continue;
            }

            db.Livres.Add(new Livre
            {
                Titre = $"Livre de test {numero:D2}",
                Isbn = isbn,
                Resume = $"Fiche fictive pour tester le catalogue MediaLib ({numero}).",
                AnneePublication = 1990 + numero,
                NombreExemplaires = 3,
                NombreDisponibles = 3,
                AuteurId = auteurIds[(numero - 1) % auteurIds.Count],
                CategorieId = categorieIds[(numero - 1) % categorieIds.Count]
            });
        }

        await db.SaveChangesAsync();
    }
    public static async Task AjouterRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { "Membre", "Bibliothecaire", "Admin" };

        foreach (var nomRole in roles)
        {
            if (await roleManager.RoleExistsAsync(nomRole))
            {
                continue;
            }

            var resultat = await roleManager.CreateAsync(new IdentityRole(nomRole));

            if (!resultat.Succeeded)
            {
                var erreurs = string.Join("; ", resultat.Errors.Select(e => e.Description));
                throw new InvalidOperationException(
                    $"Impossible de créer le rôle '{nomRole}' : {erreurs}");
            }
        }
    }
    public static async Task AjouterComptesTestAsync(
    UserManager<Utilisateur> userManager,
    IConfiguration configuration)
    {
        var comptes = new (string Role, string Email, string Prenom)[]
        {
        ("Membre", "membre@medialib.test", "Membre"),
        ("Bibliothecaire", "bibliothecaire@medialib.test", "Bibliothecaire"),
        ("Admin", "admin@medialib.test", "Admin")
        };

        foreach (var (role, email, prenom) in comptes)
        {
            var utilisateur = await userManager.FindByEmailAsync(email);

            if (utilisateur is null)
            {
                var motDePasse = configuration[$"ComptesTest:{role}"];

                if (string.IsNullOrWhiteSpace(motDePasse))
                {
                    throw new InvalidOperationException(
                        $"Le secret 'ComptesTest:{role}' est manquant.");
                }

                utilisateur = new Utilisateur
                {
                    UserName = email,
                    Email = email,
                    Prenom = prenom,
                    Nom = "Test"
                };

                var creation = await userManager.CreateAsync(utilisateur, motDePasse);

                if (!creation.Succeeded)
                {
                    var erreurs = string.Join("; ", creation.Errors.Select(e => e.Description));
                    throw new InvalidOperationException(
                        $"Impossible de créer le compte '{email}' : {erreurs}");
                }
            }

            if (!await userManager.IsInRoleAsync(utilisateur, role))
            {
                var attribution = await userManager.AddToRoleAsync(utilisateur, role);

                if (!attribution.Succeeded)
                {
                    var erreurs = string.Join("; ", attribution.Errors.Select(e => e.Description));
                    throw new InvalidOperationException(
                        $"Impossible d'attribuer le rôle '{role}' à '{email}' : {erreurs}");
                }
            }
        }
    }
}