using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ListVendasDto
    {
        public DateTime DataHora { get; set; }
        public decimal Valor { get; set; }
        public string NomeCliente { get; set; }
        public List<ProdutosVendaDto>? ProdutosVendas { get; set; }
        public DateTime CreatedAt { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public VendaStatus Status { get; set; }
    }
    public class VendaDto
    {
        [Required]
        public string NomeCliente { get; set; }
        [Required]
        public List<CriarProdutosVendaDto>? ProdutosVenda { get; set; }
    }
    public class AtualizarVendaDto
    {
        [Required]
        public string NomeCliente { get; set; }
        [Required]
        public List<CriarProdutosVendaDto>? ProdutosVenda { get; set; }
        [Required]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public VendaStatus Status { get; set; }
    }
}