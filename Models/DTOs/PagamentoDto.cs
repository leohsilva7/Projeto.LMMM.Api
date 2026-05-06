using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class PagamentoDto
    {
        public DateTime DataPagamento { get; set; }
        public decimal Valor { get; set; }
        public string Descricao { get; set; }
        public DateTime DataVencimento { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Status Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class CriarPagamentoDto
    {
        [Required]
        public DateTime DataPagamento { get; set; }
        [Required]
        public decimal Valor { get; set; }
        [Required]
        public string Descricao { get; set; }
        [Required]
        public DateTime DataVencimento { get; set; }
    }
}