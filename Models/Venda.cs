using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Projeto.LMMM.Api.Models
{
    public class Venda
    {
        public int Id { get; set; }
        public DateTime DataHora { get; set; }
        public string NomeCliente { get; set; }
        public List<ProdutosVenda>? ProdutosVendas { get; set; }
    }
}
