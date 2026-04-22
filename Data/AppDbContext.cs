using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Models;

namespace Projeto.LMMM.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions options) : base(options)
        {
        }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Parceiro> Parceiros { get; set; }
        public DbSet<Produto> Produtos { get; set; }
        public DbSet<Entrada> Entradas { get; set; }
        public DbSet<Venda> Vendas { get; set; }
        public DbSet<ProdutosVenda> ProdutosVendas { get; set; }
        public DbSet<Pagamento> Pagamentos { get; set; }
        public DbSet<Recebimento> Recebimentos { get; set; }
        public DbSet<Funcionario> Funcionarios { get; set; }
        public DbSet<Holerite> Holerites { get; set; }
    }
}
