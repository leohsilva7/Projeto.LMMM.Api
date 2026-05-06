using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    public class Entrada : ISoftDeletable
    {
        public int Id { get; set; }
        public int? ProdutoId { get; set; }
        public Produto? Produto { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
        public string? Motivo { get; set; }
        public bool Saida { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; }
    }
}