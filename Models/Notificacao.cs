using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models;

public class Notificacao : ISoftDeletable
{
    public int Id { get; set; }
    public string Descricao { get; set; }
    public NotificacaoTipo Tipo { get; set; }
    public DateTime DataHora { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public enum NotificacaoTipo
{
    Update,
    Delete,
    Create
}