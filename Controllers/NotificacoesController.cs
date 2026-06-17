using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models.DTOs;

namespace Projeto.LMMM.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificacoesController(AppDbContext context) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult> Get() 
        {
            var notificacoes = await context.Notificacoes
                .AsNoTracking()
                .Select(n => new NotificacaoDto
                {
                    Id = n.Id,
                    Descricao = n.Descricao,
                    Tipo = n.Tipo,
                    DataHora = n.DataHora
                })
                .ToListAsync();
            return Ok(new {data = notificacoes});
        }
    }
}
