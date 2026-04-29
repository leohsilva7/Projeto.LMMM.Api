namespace Projeto.LMMM.Api.Models
{
    public class Pagamento
    {
        public int Id { get; set; }
        public int? HoleriteId { get; set; }
        public Holerite? Holerite { get; set; }
        public DateTime DataPagamento { get; set; }
        public decimal Valor { get; set; }
        public string Descricao { get; set; }
        public DateTime DataVencimento { get; set; }
        public Status Status { get; set; }
    }
    public enum Status
    {
        Pendente,
        Pago,
        Atrasado
    }
}               
