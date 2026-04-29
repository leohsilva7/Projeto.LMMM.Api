namespace Projeto.LMMM.Api.Models
{
    public class ProdutosVenda
    {
        public int Id { get; set; }
        public int ProdutoId { get; set; }
        public Produto? Produto { get; set; }
        public DateTime DataHora { get; set; }
        public int VendaId { get; set; }
        public Venda? Venda { get; set; }
        public decimal ValorUn { get; set; }
        public int Qtd { get; set; }
    }
}
