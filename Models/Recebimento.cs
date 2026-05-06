using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    public class Recebimento : ISoftDeletable
    {
        public int Id { get; set; }
        public decimal Valor { get; set; }
        public int? VendaId { get; set; }
        public Venda? Venda { get; set; }
        public string Descricao { get; set; }
        public DateTime DataRecebimento { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; }
    }
}