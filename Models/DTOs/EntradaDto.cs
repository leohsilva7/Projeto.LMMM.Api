namespace Projeto.LMMM.Api.Models.DTOs
{
    public class EntradaDto
    {
        public string NomeProduto { get; set; }
        public string NomeFornecedor { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
        public string Tipo { get; set; }
        public string? Motivo { get; set; }
    }
    public class CriarEntradaDto
    {
        public int FornecedorId { get; set; }
        public int ProdutoId { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
        public string? Motivo { get; set; }
    }
}
