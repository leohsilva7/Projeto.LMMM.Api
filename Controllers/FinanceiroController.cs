using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Extensions;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using Projeto.LMMM.Api.Models.DTOs.Pagination;
using Projeto.LMMM.Api.Services;

namespace Projeto.LMMM.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FinanceiroController(AppDbContext context) : ControllerBase
{
    // Saldo
    [HttpGet("/api/Financeiro/saldo")]
    public async Task<ActionResult> GetSaldo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        decimal? totalRecebimentos = await context.Recebimentos
            .AsNoTracking()
            .Where(r =>
                r.DataRecebimento >= dateInicio &&
                r.DataRecebimento < dateFim
            )
            .SumAsync(r => r.Valor);
        decimal? totalPagamentos = await context.Pagamentos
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
    [HttpGet("/api/Pagamentos")]
    public async Task<ActionResult<List<PagamentoDto>>> GetPagamentos([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

        var pagamentos = context.Pagamentos
            .AsNoTracking()
            .Select(p => new PagamentoDto
            {
                Id = p.Id,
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

    [HttpGet("/api/Pagamentos/pendentes")]
    public async Task<ActionResult> GetPagamentosPendentes([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        var pagamentosPendentes = await context.Pagamentos
            .AsNoTracking()
            .Where(p =>
                p.DataPagamento >= dateInicio &&
                p.DataPagamento < dateFim &&
                p.Status != Status.Pago
            )
            .CountAsync();
        return StatusCode(200, new { year, month, dateInicio, dateFim, pagamentosPendentes });
    }

    [HttpGet("/api/Pagamentos/resumo")]
    public async Task<ActionResult> GetPagamentosResumo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        decimal? total = await context.Pagamentos
            .AsNoTracking()
            .Where(p =>
                p.DataPagamento >= dateInicio &&
                p.DataPagamento < dateFim
            )
            .SumAsync(p => p.Valor);
        return StatusCode(200, new { year, month, total });
    }

    [HttpGet("/api/Pagamentos/{id}")]
    public async Task<ActionResult<PagamentoDto>> GetPagamentoById(int id)
    {
        var pagamento = await context.Pagamentos.FindAsync(id);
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

    [HttpPost("/api/Pagamentos")]
    public async Task<IActionResult> CreatePagamento([FromBody] CriarPagamentoDto dto,
        [FromServices] NotificacaoService notificacao)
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
        context.Pagamentos.Add(pagamento);
        notificacao.Create($"Conta A Pagar Referente: {pagamento.Descricao}, Valor: {pagamento.Valor}",
            NotificacaoTipo.Create);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Pagamento Criado Com Sucesso" });
    }

    [HttpPut("/api/Pagamentos/{id}")]
    public async Task<IActionResult> UpdatePagamento(int id, PagamentoDto dto,
        [FromServices] NotificacaoService notificacao)
    {
        var pagamento = await context.Pagamentos.FindAsync(id);
        if (pagamento == null) return StatusCode(404, new { message = "Pagamento Não Encontrado" });
        pagamento.DataPagamento = dto.DataPagamento;
        pagamento.DataVencimento = dto.DataVencimento;
        pagamento.Valor = dto.Valor;
        pagamento.Descricao = dto.Descricao;
        pagamento.Status = dto.Status;

        notificacao.Create($"Conta A Pagar Referente: {pagamento.Descricao}, Valor: {pagamento.Valor} Atualizada",
            NotificacaoTipo.Update);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Pagamento Atualizado Com Sucesso" });
    }

    [HttpDelete("/api/Pagamentos/{id}")]
    public async Task<IActionResult> DeletePagamento(int id, [FromServices] NotificacaoService notificacao)
    {
        var pagamento = await context.Pagamentos.FindAsync(id);
        if (pagamento == null) return StatusCode(404, new { message = "Pagamento Não Encontrado" });
        notificacao.Create($"Conta A Pagar ${pagamento.Id} Valor: {pagamento.Valor} Excluída", NotificacaoTipo.Delete);
        context.Pagamentos.Remove(pagamento);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Pagamento Deletado Com Sucesso" });
    }

    // Recebimentos
    [HttpGet("/api/Recebimentos")]
    public async Task<ActionResult<List<RecebimentoDto>>> GetRecebimentos([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var recebimentos = context.Recebimentos
            .AsNoTracking()
            .Select(r => new RecebimentoDto
            {
                Id = r.Id,
                DataRecebimento = r.DataRecebimento,
                Valor = r.Valor,
                Descricao = r.Descricao
            });
        var response = await recebimentos.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/api/Recebimentos/resumo")]
    public async Task<ActionResult> GetRecebimentosResumo([FromQuery] int year, [FromQuery] int month)
    {
        DateTime? dataInicio = new DateTime(year, month, 1);
        DateTime? dataFim = dataInicio.Value.AddMonths(1);

        decimal? total = await context.Recebimentos
            .AsNoTracking()
            .Where(r =>
                r.DataRecebimento >= dataInicio &&
                r.DataRecebimento < dataFim
            )
            .SumAsync(r => r.Valor);
        return StatusCode(200, new { year, total, month });
    }

    [HttpGet("/api/Recebimentos/{id}")]
    public async Task<ActionResult<RecebimentoDto>> GetRecebimento(int id)
    {
        var recebimento = await context.Recebimentos.FindAsync(id);
        if (recebimento == null) return NotFound();
        var recebimentoResponse = new RecebimentoDto
        {
            Valor = recebimento.Valor,
            Descricao = recebimento.Descricao,
            DataRecebimento = recebimento.DataRecebimento
        };
        return StatusCode(200, new { data = recebimentoResponse });
    }

    [HttpPost("/api/Recebimentos")]
    public async Task<IActionResult> CreateRecebimento(RecebimentoDto dto,
        [FromServices] NotificacaoService notificacao)
    {
        var recebimento = new Recebimento
        {
            Valor = dto.Valor,
            Descricao = dto.Descricao,
            DataRecebimento = dto.DataRecebimento,
            CreatedAt = DateTime.Now
        };
        context.Recebimentos.Add(recebimento);
        notificacao.Create($"Recebimento Referente: {recebimento.Descricao} Valor: {recebimento.Valor}",
            NotificacaoTipo.Create);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Recebimento Criado Com Sucesso" });
    }

    [HttpPut("/api/Recebimentos/{id}")]
    public async Task<IActionResult> UpdateRecebimento(int id, RecebimentoDto dto,
        [FromServices] NotificacaoService notificacao)
    {
        var recebimento = await context.Recebimentos.FindAsync(id);
        if (recebimento == null) return StatusCode(404, new { message = "Recebimento Não Encontrado" });
        recebimento.Valor = dto.Valor;
        recebimento.Descricao = dto.Descricao;
        recebimento.DataRecebimento = dto.DataRecebimento;

        notificacao.Create($"Recebimento Referente: {recebimento.Descricao} Valor: {recebimento.Valor} Atualizado",
            NotificacaoTipo.Update);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Recebimento Atualizado Com Sucesso" });
    }

    [HttpDelete("/api/Recebimentos/{id}")]
    public async Task<IActionResult> DeleteRecebimento(int id, [FromServices] NotificacaoService notificacao)
    {
        var recebimento = await context.Recebimentos.FindAsync(id);
        if (recebimento == null) return StatusCode(404, new { message = "Recebimento Não Encontrado" });
        recebimento.DeletedAt = DateTime.Now;
        notificacao.Create($"Recebimento Referente: {recebimento.Descricao} Valor: {recebimento.Valor} Excluído",
            NotificacaoTipo.Delete);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Recebimento Deletado Com Sucesso" });
    }
}