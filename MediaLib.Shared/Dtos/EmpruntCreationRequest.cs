using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared.Dtos;

public class EmpruntCreationRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Choisis un livre valide.")]
    public int LivreId { get; set; }
}