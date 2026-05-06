using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class RecebimentoDto
    {
        [Required]
        public decimal Valor { get; set; }
        [Required]
        public string Descricao { get; set; }
        [Required]
        public DateTime DataRecebimento { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}