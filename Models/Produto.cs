using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Models.DTOs;

namespace Projeto.LMMM.Api.Models
{
    [Index(nameof(Codigo), IsUnique = true)]
    public class Produto
    {
        public int Id { get; set; }
        public int FornecedorId { get; set; }
        public Parceiro? Fornecedor { get; set; }
        public string Nome { get; set; }
        public string Codigo { get; set; }
        public string Descricao { get; set; }
        public int EstoqueMin { get; set; }
        public int EstoqueMax { get; set; }
        public decimal Valor { get; set; }
        public Categoria Categoria { get; set; }
        public string Marca { get; set; }
        public int QtdEstoque { get; set; }

        public List<ProdutosVenda>? ProdutosVendas { get; set; }
        public List<Entrada>? Entradas { get; set; }
    }
}
