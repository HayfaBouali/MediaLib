using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class StatutUtilisateurRequest
{
    [Required(ErrorMessage = "Indique si le compte doit être actif ou inactif.")]
    public bool? EstActif { get; set; }
}