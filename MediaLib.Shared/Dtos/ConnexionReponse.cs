namespace MediaLib.Shared.Dtos;

public record ConnexionReponse(
    string AccessToken,
    string TokenType,
    int ExpiresIn,
    string RefreshToken);