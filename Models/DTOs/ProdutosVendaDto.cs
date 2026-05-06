using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ProdutosVendaDto
    {
        public int ProdutoId { get; set; }
        public string NomeCliente { get; set; }
        public DateTime DataHora { get; set; }
        public decimal ValorUn { get; set; }
        public int Qtd { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class CriarProdutosVendaDto
    {
        [Required]
        public int ProdutoId { get; set; }
        [Required]
        public DateTime DataHora { get; set; }
        [Required]
        public int Qtd { get; set; }
        [Required]
        public decimal ValorUn { get; set; }
    }
}