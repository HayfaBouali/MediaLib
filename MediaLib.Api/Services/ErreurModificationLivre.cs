namespace MediaLib.Api.Services;

public enum ErreurModificationLivre
{
    LivreIntrouvable,
    IsbnInvalide,
    IsbnDejaUtilise,
    AuteurIntrouvable,
    CategorieIntrouvable,
    StockInsuffisant,
    ReferenceModifiee
}