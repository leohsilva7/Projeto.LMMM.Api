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
        public Categoria Categoria { get; set; }
        public string Marca { get; set; }
        public int QtdEstoque { get; set; }
    }
    public class CriarProdutoDto
    {
        public string Nome { get; set; }
        public int FornecedorId { get; set; }
        public string Descricao { get; set; }
        public string Codigo { get; set; }
        public int EstoqueMin { get; set; }
        public int EstoqueMax { get; set; }
        public decimal Valor { get; set; }
        public Categoria Categoria { get; set; }
        public string Marca { get; set; }
        public int QtdEstoque { get; set; }
    }
    public enum Categoria
    {

    }
}
