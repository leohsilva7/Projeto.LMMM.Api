namespace Projeto.LMMM.Api.Models.DTOs
{
    public class EntradaDto
    {
        public string NomeProduto { get; set; }
        public string NomeFornecedor { get; set; }
        public DateTime DataHora { get; set; }
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
    }
}
