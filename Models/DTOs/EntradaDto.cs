using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class EntradaDto
    {
        public string NomeProduto { get; set; }
        public string NomeFornecedor { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
    }
    public class CriarEntradaDto
    {
        [Required]
        public int ProdutoId { get; set; }
        [Required]
        public DateTime DataHora { get; set; }
        [Required]
        public int Qtd { get; set; }
        [Required]
        public decimal Valor { get; set; }
    }
}
