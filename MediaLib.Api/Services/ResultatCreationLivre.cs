using MediaLib.Shared.Dtos;

namespace MediaLib.Api.Services;

public enum ErreurCreationLivre
{
    IsbnInvalide,
    IsbnDejaUtilise,
    AuteurIntrouvable,
    CategorieIntrouvable,
    ReferenceModifiee
}

public record ResultatCreationLivre(
    LivreDetailDto? Livre,
    ErreurCreationLivre? Erreur);