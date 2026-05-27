using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;
using Projeto.LMMM.Api.Models;
using System.Linq.Expressions;

namespace Projeto.LMMM.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Parceiro> Parceiros { get; set; }
    public DbSet<Produto> Produtos { get; set; }
    public DbSet<Entrada> Entradas { get; set; }
    public DbSet<Venda> Vendas { get; set; }
    public DbSet<ProdutosVenda> ProdutosVendas { get; set; }
    public DbSet<Pagamento> Pagamentos { get; set; }
    public DbSet<Recebimento> Recebimentos { get; set; }
    public DbSet<Funcionario> Funcionarios { get; set; }
    public DbSet<Holerite> Holerites { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProdutosVenda>()
            .HasOne(pv => pv.Produto)
            .WithMany(p => p.ProdutosVendas)
            .HasForeignKey(pv => pv.ProdutoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProdutosVenda>()
            .HasOne(pv => pv.Venda)
            .WithMany(v => v.ProdutosVendas)
            .HasForeignKey(pv => pv.VendaId)
            .OnDelete(DeleteBehavior.Restrict);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(ConvertFilterExpression(entityType.ClrType));
                var propriedadeAtivo = entityType.FindProperty("Ativo");
                if (propriedadeAtivo is not null)
                {
                    var indicesUnicos = entityType.GetIndexes().Where(i => i.IsUnique);

                    foreach (var index in indicesUnicos)
                    {
                        index.SetFilter("[Ativo] = 1");
                    }
                }
            }
        }
    }

    // Método auxiliar para criar a expressão de filtro x => x.DataDelecao == null
    private static LambdaExpression ConvertFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(ISoftDeletable.DeletedAt));
        var nullConstant = Expression.Constant(null, typeof(DateTime?));
        var comparison = Expression.Equal(property, nullConstant);
        return Expression.Lambda(comparison, parameter);
    }
}