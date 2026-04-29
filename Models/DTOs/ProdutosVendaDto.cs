namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ProdutosVendaDto
    {
        public string NomeProduto { get; set; }
        public string NomeCliente { get; set; }
        public DateTime DataHora { get; set; }
        public decimal ValorUn { get; set; }
        public int Qtd { get; set; }
    }
    public class CriarProdutosVendaDto
    {
        public string NomeCliente { get; set; }
        public decimal ValorUn { get; set; }
        public int Qtd { get; set; }
        public int ProdutoId { get; set; }
    }
}
