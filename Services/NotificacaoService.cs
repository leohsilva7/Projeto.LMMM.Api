using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models;

namespace Projeto.LMMM.Api.Services;

public class NotificacaoService(AppDbContext context)
{
    public void Create(string descricao, NotificacaoTipo tipo)
    {
        var newNotificacao = new Notificacao
        {
            Descricao = descricao,
            Tipo = tipo,
            DataHora = DateTime.Now
        };
        context.Notificacoes.Add(newNotificacao);
    }
}