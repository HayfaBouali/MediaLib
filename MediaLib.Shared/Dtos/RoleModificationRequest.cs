using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class RoleModificationRequest
{
    [Required(ErrorMessage = "Le rôle est obligatoire.")]
    [RegularExpression(
        "^(Membre|Bibliothecaire|Admin)$",
        ErrorMessage = "Le rôle doit être Membre, Bibliothecaire ou Admin.")]
    public string Role { get; set; } = string.Empty;
}