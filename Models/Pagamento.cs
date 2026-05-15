using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models;

[Index(nameof(DeletedAt), nameof(DataPagamento))]
public class Pagamento : ISoftDeletable
{
    public int Id { get; set; }
    public int? HoleriteId { get; set; }
    public Holerite? Holerite { get; set; }
    public DateTime DataPagamento { get; set; }
    public decimal Valor { get; set; }
    public string Descricao { get; set; }
    public DateTime DataVencimento { get; set; }
    public Status Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? DeletedAt { get; set; }
}

public enum Status
{
    Pendente,
    Pago,
    Atrasado
}