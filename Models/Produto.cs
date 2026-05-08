using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    [Index(nameof(Codigo), IsUnique = true)]
    public class Produto : ISoftDeletable
    {
        public int Id { get; set; }
        public int FornecedorId { get; set; }
        public Parceiro? Fornecedor { get; set; }
        public int CategoriaId { get; set; }
        public Categoria? Categoria { get; set; }
        public string Nome { get; set; }
        public string Codigo { get; set; }
        public string Descricao { get; set; }
        public int EstoqueMin { get; set; }
        public int EstoqueMax { get; set; }
        public decimal Valor { get; set; }
        public string Marca { get; set; }
        public int QtdEstoque { get; set; }
        public bool Ativo { get; set; } = true;
        public List<ProdutosVenda>? ProdutosVendas { get; set; }
        public List<Entrada>? Entradas { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; }
    }
}