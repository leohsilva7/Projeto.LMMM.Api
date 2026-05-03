namespace Projeto.LMMM.Api.Models
{
    public class Entrada
    {
        public int Id { get; set; }
        public int? ProdutoId { get; set; }
        public Produto? Produto { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
        public string? Motivo { get; set; }
        public bool Saida { get; set; } = false;
    }
}
