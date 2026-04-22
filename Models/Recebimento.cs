namespace Projeto.LMMM.Api.Models
{
    public class Recebimento
    {
        public int Id { get; set; }
        public decimal Valor { get; set; }
        public string Descricao { get; set; }
        public DateTime DataRecebimento { get; set; }
    }
}
