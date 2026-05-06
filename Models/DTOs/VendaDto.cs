using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ListVendasDto
    {
        public DateTime DataHora { get; set; }
        public decimal Valor { get; set; }
        public string NomeCliente { get; set; }
        public List<ProdutosVenda>? ProdutosVendas { get; set; }
    }
    public class VendaDto
    {
        [Required]
        public string NomeCliente { get; set; }
        [Required]
        public List<CriarProdutosVendaDto>? ProdutosVenda { get; set; }
    }
}
