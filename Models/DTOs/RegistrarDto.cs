using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class RegistrarDto
    {
        [Required]
        public string Nome { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string Senha { get; set; }
    }
}
