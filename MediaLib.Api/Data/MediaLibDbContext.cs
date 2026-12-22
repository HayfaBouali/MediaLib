using MediaLib.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediaLib.Api.Data;

public class MediaLibDbContext : IdentityDbContext<Utilisateur>
{
    public MediaLibDbContext(DbContextOptions<MediaLibDbContext> options)
        : base(options)
    {
    }

    public DbSet<Auteur> Auteurs => Set<Auteur>();
    public DbSet<Categorie> Categories => Set<Categorie>();
    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Emprunt> Emprunts => Set<Emprunt>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Utilisateur>()
            .Property(utilisateur => utilisateur.EstActif)
            .HasDefaultValue(true);

        builder.Entity<Livre>()
            .HasIndex(livre => livre.Isbn)
            .IsUnique();

        builder.Entity<Livre>()
            .HasOne(livre => livre.Auteur)
            .WithMany()
            .HasForeignKey(livre => livre.AuteurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Livre>()
            .HasOne(livre => livre.Categorie)
            .WithMany()
            .HasForeignKey(livre => livre.CategorieId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Emprunt>()
            .HasOne(emprunt => emprunt.Livre)
            .WithMany()
            .HasForeignKey(emprunt => emprunt.LivreId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<RefreshToken>(entity =>
        {
            entity.Property(token => token.Empreinte)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasIndex(token => token.Empreinte)
                .IsUnique();

            entity.HasOne(token => token.Utilisateur)
                .WithMany()
                .HasForeignKey(token => token.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}