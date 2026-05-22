using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;

namespace Projeto.LMMM.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardController (AppDbContext context) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        [HttpGet("/dashboard/resumo")]
        public async Task<ActionResult> GetDashboardResumo([FromQuery] int year, [FromQuery] int month)
        {
            DateTime? dateInicio = new DateTime(year, month, 1);
            DateTime? dateFim = dateInicio.Value.AddMonths(1);
            var totalProdutos = await _context.Produtos.AsNoTracking().CountAsync();
            var estoqueCritico = await _context.Produtos
                .AsNoTracking()
                .Where(p => p.QtdEstoque <= p.EstoqueMin)
                .CountAsync();
            var pagamentosPendentes = await _context.Pagamentos
                .AsNoTracking()
                .Where(p =>
                    p.DataPagamento >= dateInicio &&
                    p.DataPagamento < dateFim &&
                    p.Status != Status.Pago
                )
                .CountAsync();
            return StatusCode(200, new
            {
                year,
                month,
                dateInicio,
                dateFim,
                totalProdutos,
                estoqueCritico,
                pagamentosPendentes
            });
        }
        [HttpGet("/vendas/dia")]
        public async Task<ActionResult<DashboardVendasDto>> GetPedidosDia([FromQuery] int dias = 30)
        {
            var dateLimite = DateTime.Now.AddDays(-dias);
            var dados = await _context.Vendas
                .AsNoTracking()
                .Where(v => v.DataHora >= dateLimite)
                .GroupBy(v => v.DataHora.Date)
                .Select(group => new DashboardVendasDto
                {
                    Data = DateOnly.FromDateTime(group.Key),
                    TotalPedidos = group.Count(),
                    TotalFaturamento = group
                        .Where(v => v.Status == VendaStatus.Concluida)
                        .SelectMany(v => v.ProdutosVendas)
                        .Sum(pv => pv.ValorUn * pv.Qtd)
                })
                .OrderBy(dto => dto.Data)
                .ToListAsync();
            return StatusCode(200, dados);
        }
    }
}
