using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models;

[Index(nameof(DeletedAt), nameof(DataHora))]
public class Venda : ISoftDeletable
{
    public int Id { get; set; }
    public DateTime DataHora { get; set; }
    public decimal Valor { get; set; }
    public int ParceiroId { get; set; }
    public Parceiro? Cliente { get; set; }
    public List<ProdutosVenda>? ProdutosVendas { get; set; }
    public VendaStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? DeletedAt { get; set; }
}

public enum VendaStatus
{
    Pendente,
    Concluida,
    Cancelada
}