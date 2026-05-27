using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Extensions;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using Projeto.LMMM.Api.Models.DTOs.Pagination;

namespace Projeto.LMMM.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FinanceiroController : ControllerBase
{
    private readonly AppDbContext _context;

    public FinanceiroController(AppDbContext context)
    {
        _context = context;
    }
    // Saldo
    [HttpGet("/saldo")]
    public async Task<ActionResult> GetSaldo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        decimal? totalRecebimentos = await _context.Recebimentos
            .AsNoTracking()
            .Where(r =>
                r.DataRecebimento >= dateInicio &&
                r.DataRecebimento < dateFim
            )
            .SumAsync(r => r.Valor);
        decimal? totalPagamentos = await _context.Pagamentos
            .AsNoTracking()
            .Where(p =>
                p.DataPagamento >= dateInicio &&
                p.DataPagamento < dateFim
            )
            .SumAsync(p => p.Valor);
        return StatusCode(200, new
        {
            year,
            month,
            dateInicio,
            dateFim,
            totalRecebimentos,
            totalPagamentos,
            saldo = totalRecebimentos - totalPagamentos
        });
    }
    // Pagamentos
    [HttpGet("/pagamentos")]
    public async Task<ActionResult<List<PagamentoDto>>> GetPagamentos([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

        var pagamentos = _context.Pagamentos
            .AsNoTracking()
            .Select(p => new PagamentoDto
            {
                DataPagamento = p.DataPagamento,
                DataVencimento = p.DataVencimento,
                Valor = p.Valor,
                Descricao = p.Descricao,
                Status = p.Status,
                CreatedAt = p.CreatedAt
            });
        var response = await pagamentos.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/pagamentos/resumo")]
    public async Task<ActionResult> GetPagamentosResumo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        decimal? total = await _context.Pagamentos
            .AsNoTracking()
            .Where(p =>
                p.DataPagamento >= dateInicio &&
                p.DataPagamento < dateFim
            )
            .SumAsync(p => p.Valor);
        return StatusCode(200, new { year, month, total });
    }

    [HttpGet("/pagamentos/{id}")]
    public async Task<ActionResult<PagamentoDto>> GetPagamentoById(int id)
    {
        var pagamento = await _context.Pagamentos.FindAsync(id);
        if (pagamento == null) return StatusCode(404, new { message = "Pagamento Não Encontrado" });
        var pagamentoDto = new PagamentoDto
        {
            DataPagamento = pagamento.DataPagamento,
            DataVencimento = pagamento.DataVencimento,
            Valor = pagamento.Valor,
            Descricao = pagamento.Descricao,
            Status = pagamento.Status,
            CreatedAt = pagamento.CreatedAt
        };
        return StatusCode(200, new { pagamentoDto });
    }

    [HttpPost("/pagamentos")]
    public async Task<IActionResult> CreatePagamento([FromBody] CriarPagamentoDto dto)
    {
        var pagamento = new Pagamento
        {
            DataPagamento = dto.DataPagamento,
            DataVencimento = dto.DataVencimento,
            Valor = dto.Valor,
            Descricao = dto.Descricao,
            Status = Status.Pendente,
            CreatedAt = DateTime.Now
        };
        _context.Pagamentos.Add(pagamento);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { message = "Pagamento Criado Com Sucesso" });
    }

    [HttpPut("/pagamentos/{id}")]
    public async Task<IActionResult> UpdatePagamento(int id, PagamentoDto dto)
    {
        var pagamento = await _context.Pagamentos.FindAsync(id);
        if (pagamento == null) return StatusCode(404, new { message = "Pagamento Não Encontrado" });
        pagamento.DataPagamento = dto.DataPagamento;
        pagamento.DataVencimento = dto.DataVencimento;
        pagamento.Valor = dto.Valor;
        pagamento.Descricao = dto.Descricao;
        pagamento.Status = dto.Status;

        await _context.SaveChangesAsync();
        return StatusCode(200, new { message = "Pagamento Atualizado Com Sucesso" });
    }

    [HttpDelete("/pagamentos/{id}")]
    public async Task<IActionResult> DeletePagamento(int id)
    {
        var pagamento = await _context.Pagamentos.FindAsync(id);
        if (pagamento == null) return StatusCode(404, new { message = "Pagamento Não Encontrado" });
        _context.Pagamentos.Remove(pagamento);
        await _context.SaveChangesAsync();
        return StatusCode(200, new { message = "Pagamento Deletado Com Sucesso" });
    }

    // Recebimentos
    [HttpGet("/recebimentos")]
    public async Task<ActionResult<List<RecebimentoDto>>> GetRecebimentos([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var recebimentos = _context.Recebimentos
            .AsNoTracking()
            .Select(r => new RecebimentoDto
            {
                DataRecebimento = r.DataRecebimento,
                Valor = r.Valor,
                Descricao = r.Descricao
            });
        var response = await recebimentos.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/recebimentos/resumo")]
    public async Task<ActionResult> GetRecebimentosResumo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dataInicio = new DateTime(year, month, 1);
        DateTime? dataFim = dataInicio.Value.AddMonths(1);

        decimal? total = await _context.Recebimentos
            .AsNoTracking()
            .Where(r =>
                r.DataRecebimento >= dataInicio &&
                r.DataRecebimento < dataFim
            )
            .SumAsync(r => r.Valor);
        return StatusCode(200, new { year, total, month });
    }

    [HttpGet("/recebimentos/{id}")]
    public async Task<ActionResult<RecebimentoDto>> GetRecebimento(int id)
    {
        var recebimento = await _context.Recebimentos.FindAsync(id);
        if (recebimento == null) return NotFound();
        var recebimentoResponse = new RecebimentoDto
        {
            Valor = recebimento.Valor,
            Descricao = recebimento.Descricao,
            DataRecebimento = recebimento.DataRecebimento
        };
        return StatusCode(200, new { data = recebimentoResponse });
    }

    [HttpPost("/recebimentos")]
    public async Task<IActionResult> CreateRecebimento(RecebimentoDto dto)
    {
        var recebimento = new Recebimento
        {
            Valor = dto.Valor,
            Descricao = dto.Descricao,
            DataRecebimento = dto.DataRecebimento,
            CreatedAt = DateTime.Now
        };
        _context.Recebimentos.Add(recebimento);
        await _context.SaveChangesAsync();
        return StatusCode(201, new { message = "Recebimento Criado Com Sucesso" });
    }

    [HttpPut("/recebimentos/{id}")]
    public async Task<IActionResult> UpdateRecebimento(int id, RecebimentoDto dto)
    {
        var recebimento = await _context.Recebimentos.FindAsync(id);
        if (recebimento == null) return StatusCode(404, new { message = "Recebimento Não Encontrado" });
        recebimento.Valor = dto.Valor;
        recebimento.Descricao = dto.Descricao;
        recebimento.DataRecebimento = dto.DataRecebimento;
        await _context.SaveChangesAsync();
        return StatusCode(200, new { message = "Recebimento Atualizado Com Sucesso" });
    }

    [HttpDelete("/recebimentos/{id}")]
    public async Task<IActionResult> DeleteRecebimento(int id)
    {
        var recebimento = await _context.Recebimentos.FindAsync(id);
        if (recebimento == null) return StatusCode(404, new { message = "Recebimento Não Encontrado" });
        recebimento.DeletedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return StatusCode(200, new { message = "Recebimento Deletado Com Sucesso" });
    }
}