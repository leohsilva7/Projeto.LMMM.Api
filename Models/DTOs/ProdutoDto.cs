using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ProdutoDto
    {
        public string Nome { get; set; }
        public string NomeFornecedor { get; set; }
        public string Descricao { get; set; }
        public string Codigo { get; set; }
        public int EstoqueMin { get; set; }
        public int EstoqueMax { get; set; }
        public decimal Valor { get; set; }
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Categoria Categoria { get; set; }
        public string Marca { get; set; }
        public int QtdEstoque { get; set; }
        public bool Ativo { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    public class CriarProdutoDto
    {
        [Required]
        public string Nome { get; set; }
        [Required]
        public int FornecedorId { get; set; }
        [Required]
        public string Descricao { get; set; }
        [Required]
        public string Codigo { get; set; }
        [Required]
        public int EstoqueMin { get; set; }
        [Required]
        public int EstoqueMax { get; set; }
        [Required]
        public decimal Valor { get; set; }
        [Required]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public Categoria Categoria { get; set; }
        [Required]
        public string Marca { get; set; }
        [Required]
        public int QtdEstoque { get; set; }
        public bool Ativo { get; set; }
    }
    public enum Categoria
    {
        Teste
    }
}