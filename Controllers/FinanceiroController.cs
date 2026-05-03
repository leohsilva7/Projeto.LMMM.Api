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
    public class FinanceiroController : ControllerBase
    {
        private readonly AppDbContext _context;

        public FinanceiroController (AppDbContext context)
        {
            _context = context;
        }
        [HttpGet("/pagamentos")]
        public async Task<ActionResult<List<Pagamento>>> GetPagamento()
        {
            var pagamento = await _context.Pagamentos
                .Select(p =>  new Pagamento
                {
                    DataPagamento = DateTime.Now,
                    DataVencimento = DateTime.Now,
                    Valor = p.Valor,
                    Descricao = p.Descricao,
                    Status = p.Status,
                    Holerite = p.Holerite
                }).ToListAsync();
            return StatusCode(200, new { pagamento });
        }
        [HttpGet("/recebimentos")]
        public async Task<ActionResult<List<Recebimento>>> GetRecebimento()
        {
            var recebimento = await _context.Recebimentos
                .Select(r => new Recebimento
                {
                    DataRecebimento = DateTime.Now,
                    Valor = r.Valor,
                    Descricao = r.Descricao,
                }).ToListAsync();
            return StatusCode(200, new { recebimento });
        }
        [HttpPost("/pagamentos")]
        public async Task<IActionResult> CreatePagamento(PagamentoDto dto)
        {
            var pagamento = new Pagamento
            {
                DataPagamento = dto.DataPagamento,
                DataVencimento = dto.DataVencimento,
                Valor = dto.Valor,
                Descricao = dto.Descricao,
            };
            _context.Pagamentos.Add(pagamento);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Pagamento Criado Com Sucesso" });
        }
        [HttpPost("/recebimentos")]
        public async Task<IActionResult> CreateRecebimento(RecebimentoDto dto)
        {
            var recebimento = new Recebimento
            {
                Valor = dto.Valor,
                Descricao = dto.Descricao,
                DataRecebimento = dto.DataRecebimento,
            };
            _context.Recebimentos.Add(recebimento);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Recebimento Criado Com Sucesso" });
        }
    }
}

