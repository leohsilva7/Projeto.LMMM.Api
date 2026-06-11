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
public class PedidosController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ListVendasDto>>> GetAll([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

        var query = context.Vendas
            .AsNoTracking()
            .Select(v => new ListVendasDto
            {
                Id = v.Id,
                DataHora = v.DataHora,
                Valor = v.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn),
                NomeCliente = v.Cliente.Nome,
                CreatedAt = v.CreatedAt,
                Status = v.Status
            });

        var response = await query.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return Ok(new { response });
    }

    [HttpGet("/api/Pedidos/dashboard")]
    public async Task<ActionResult> GetDashboard([FromQuery] int year, [FromQuery] int month)
    {
        if (month < 1 || month > 12 || year < 1) return BadRequest("Ano ou mês informados são inválidos.");

        var dateInicio = new DateTime(year, month, 1);
        var dateFim = dateInicio.AddMonths(1);

        var dadosAgrupados = await context.Vendas
            .AsNoTracking()
            .Select(v => new
            {
                IsConcluida = v.Status == VendaStatus.Concluida,
                PertenceAoMes = v.Status == VendaStatus.Concluida && v.DataHora >= dateInicio && v.DataHora < dateFim,
                ValorTotalVenda = v.ProdutosVendas.Sum(pv => pv.ValorUn * pv.Qtd)
            })
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalPedidos = g.Count(x => x.IsConcluida),
                PedidosMes = g.Count(x => x.PertenceAoMes),
                FaturamentoMes = g.Where(x => x.PertenceAoMes).Sum(x => (decimal?)x.ValorTotalVenda) ?? 0,
                TicketMedio = g.Where(x => x.PertenceAoMes).Average(x => (decimal?)x.ValorTotalVenda) ?? 0
            })
            .FirstOrDefaultAsync();

        if (dadosAgrupados is null)
            return Ok(new
            {
                totalPedidos = 0,
                pedidosMes = 0,
                ticketMedio = 0,
                faturamentoMes = 0,
                year,
                month
            });

        return Ok(new
        {
            totalPedidos = dadosAgrupados.TotalPedidos,
            pedidosMes = dadosAgrupados.PedidosMes,
            ticketMedio = dadosAgrupados.TicketMedio,
            faturamentoMes = dadosAgrupados.FaturamentoMes,
            year,
            month
        });
    }

    [HttpGet("/api/Pedidos/dia")]
    public async Task<ActionResult> GetPedidosDia([FromQuery] int dias = 30)
    {
        var dateLimite = DateTime.Now.AddDays(-dias);
        var dados = await context.Vendas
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

    [HttpGet("/api/Pedidos/resumo")]
    public async Task<ActionResult> GetPedidosResumo([FromQuery] int year, [FromQuery] int month, [FromQuery] int day)
    {
        DateTime? dateInicio = new DateTime(year, month, day);
        DateTime? dateFim = dateInicio.Value.AddDays(1);
        var resumo = await context.Vendas
            .AsNoTracking()
            .Where(v => v.DataHora >= dateInicio && v.DataHora < dateFim)
            .Where(v => v.Status == VendaStatus.Concluida)
            .GroupBy(v => new { v.DataHora.Date })
            .Select(g => new
            {
                Data = g.Key.Date,
                TotalVendas = g.Count(),
                ValorTotal = g.Sum(v => v.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn))
            })
            .FirstOrDefaultAsync();
        return StatusCode(200, new { resumo });
    }

    [HttpGet("/api/Pedidos/pendentes")]
    public async Task<ActionResult> GetPendentes([FromQuery] int year, int month)
    {
        DateTime? dateInicio = new DateTime(year, month, 1);
        DateTime? dateFim = dateInicio.Value.AddMonths(1);
        var pedidosPendentes = await context.Vendas
            .AsNoTracking()
            .Where(v => v.Status == VendaStatus.Pendente)
            .Where(v => v.DataHora >= dateInicio && v.DataHora < dateFim)
            .CountAsync();
        return Ok(new { pedidosPendentes });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ListVendasDto>> GetById(int id)
    {
        var vendaResponse = await context.Vendas
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new ListVendasDto
            {
                NomeCliente = v.Cliente.Nome,
                DataHora = v.DataHora,
                Valor = v.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn),
                ProdutosVendas = v.ProdutosVendas
                    .Select(pv => new ProdutosVendaDto
                    {
                        ProdutoId = pv.ProdutoId,
                        NomeCliente = v.Cliente.Nome,
                        DataHora = pv.DataHora,
                        ValorUn = pv.ValorUn,
                        Qtd = pv.Qtd,
                        CreatedAt = pv.CreatedAt
                    }).ToList(),
                CreatedAt = v.CreatedAt,
                Status = v.Status
            })
            .FirstOrDefaultAsync();

        if (vendaResponse == null) return NotFound(new { message = "Venda não encontrada." });

        return Ok(vendaResponse);
    }

    [HttpPost]
    public async Task<IActionResult> Create(VendaDto dto, [FromServices] NotificacaoService notificacao)
    {
        var parceiro = await context.Parceiros.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
        if (parceiro == null || !parceiro.Ativo)
            return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });

        if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            return BadRequest(new { message = "A venda deve possuir pelo menos um produto" });

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var produtoIdDtoOrdenados = dto.ProdutosVenda
                .Select(pv => pv.ProdutoId)
                .Distinct()
                .OrderBy(pid => pid)
                .ToList();

            var idsConcatenados = string.Join(",", produtoIdDtoOrdenados);

            var produtos = await context.Produtos
                .FromSqlRaw($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id IN ({idsConcatenados})")
                .ToDictionaryAsync(p => p.Id);

            var agora = DateTime.UtcNow;
            var itens = new List<ProdutosVenda>();

            foreach (var itemDto in dto.ProdutosVenda)
            {
                if (!produtos.TryGetValue(itemDto.ProdutoId, out var produto))
                    return BadRequest(new { message = $"Produto ID {itemDto.ProdutoId} não encontrado" });

                if (produto.QtdEstoque < itemDto.Qtd)
                    return BadRequest(new
                    {
                        message = $"Estoque Insuficiente para o Produto {produto.Nome}. Atual: {produto.QtdEstoque}"
                    });

                produto.QtdEstoque -= itemDto.Qtd;

                itens.Add(new ProdutosVenda
                {
                    ProdutoId = itemDto.ProdutoId,
                    DataHora = agora,
                    Qtd = itemDto.Qtd,
                    ValorUn = itemDto.ValorUn,
                    CreatedAt = agora
                });
            }

            var newVenda = new Venda
            {
                DataHora = agora,
                ParceiroId = dto.ParceiroId,
                ProdutosVendas = itens,
                CreatedAt = agora,
                Status = VendaStatus.Pendente
            };

            var newRecebimento = new Recebimento
            {
                Venda = newVenda,
                Valor = itens.Sum(pv => pv.Qtd * pv.ValorUn),
                Descricao = $"Recebimento referente a venda para o cliente {parceiro.Nome}",
                DataRecebimento = agora,
                CreatedAt = agora
            };

            context.Vendas.Add(newVenda);
            context.Recebimentos.Add(newRecebimento);
            notificacao.Create(newRecebimento.Descricao, NotificacaoTipo.Create);

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { id = newVenda.Id },
                new { message = "Venda Adicionada Com Sucesso!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro interno ao criar a venda" });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, AtualizarVendaDto dto,
        [FromServices] NotificacaoService notificacao)
    {
        var parceiro = await context.Parceiros.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
        if (parceiro == null || !parceiro.Ativo)
            return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });

        if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            return BadRequest(new { message = "A venda deve possuir pelo menos um produto" });

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var venda = await context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venda == null) return NotFound(new { message = "Venda Não Encontrada" });

            if (venda.Status == VendaStatus.Concluida)
                return BadRequest(new { message = "Você Não Pode Alterar uma Venda Concluída" });

            var idsAntigos = venda.ProdutosVendas?.Select(pv => pv.ProdutoId) ?? Enumerable.Empty<int>();
            var idsNovos = dto.ProdutosVenda.Select(pv => pv.ProdutoId);

            var todosIdsOrdenados = idsAntigos.Union(idsNovos).Distinct().OrderBy(id => id).ToList();

            var idsConcatenados = string.Join(",", todosIdsOrdenados);

            var produtosDb = await context.Produtos
                .FromSqlRaw($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id IN ({idsConcatenados})")
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in venda.ProdutosVendas ?? Enumerable.Empty<ProdutosVenda>())
                if (produtosDb.TryGetValue(item.ProdutoId, out var produto))
                    produto.QtdEstoque += item.Qtd;

            if (venda.ProdutosVendas != null)
                context.ProdutosVendas.RemoveRange(venda.ProdutosVendas);

            var novosItens = new List<ProdutosVenda>();
            var agora = DateTime.UtcNow;

            foreach (var itemDto in dto.ProdutosVenda)
            {
                if (!produtosDb.TryGetValue(itemDto.ProdutoId, out var produto))
                    return BadRequest(new { message = $"Produto {itemDto.ProdutoId} Não Existe" });

                if (produto.QtdEstoque < itemDto.Qtd)
                    return BadRequest(new
                    {
                        message = $"Estoque Insuficiente para o Produto: {produto.Nome}. Atual: {produto.QtdEstoque}"
                    });

                produto.QtdEstoque -= itemDto.Qtd;

                novosItens.Add(new ProdutosVenda
                {
                    ProdutoId = itemDto.ProdutoId,
                    DataHora = agora,
                    Qtd = itemDto.Qtd,
                    ValorUn = itemDto.ValorUn,
                    CreatedAt = agora
                });
            }

            venda.ParceiroId = dto.ParceiroId;
            venda.ProdutosVendas = novosItens;
            venda.Status = dto.Status;

            var recebimento = await context.Recebimentos.FirstOrDefaultAsync(r => r.VendaId == venda.Id);
            if (recebimento != null)
            {
                recebimento.Valor = venda.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn);
                recebimento.Descricao = $"Recebimento referente a venda do cliente {parceiro.Nome}";
                context.Recebimentos.Update(recebimento);
                notificacao.Create($"Venda Atualizada, {recebimento.Descricao}", NotificacaoTipo.Update);
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();


            return Ok(new { message = "Venda Atualizada Com Sucesso!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro interno ao atualizar a venda" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, [FromServices] NotificacaoService notificacao)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var venda = await context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venda == null)
                return NotFound(new { message = "Venda não encontrada." });

            if (venda.Status == VendaStatus.Cancelada || venda.DeletedAt != null)
                return BadRequest(new { message = "Esta venda já foi cancelada ou excluída anteriormente." });

            var recebimento = await context.Recebimentos.FirstOrDefaultAsync(r => r.VendaId == venda.Id);
            var now = DateTime.UtcNow;

            venda.Status = VendaStatus.Cancelada;
            venda.DeletedAt = now;

            if (venda.ProdutosVendas != null && venda.ProdutosVendas.Any())
            {
                var produtoIdsOrdenados = venda.ProdutosVendas
                    .Select(pv => pv.ProdutoId)
                    .Distinct()
                    .OrderBy(pid => pid)
                    .ToList();

                var idsConcatenados = string.Join(",", produtoIdsOrdenados);

                var produtos = await context.Produtos
                    .FromSqlRaw($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id IN ({idsConcatenados})")
                    .ToDictionaryAsync(p => p.Id);

                foreach (var item in venda.ProdutosVendas)
                {
                    if (produtos.TryGetValue(item.ProdutoId, out var produto))
                        produto.QtdEstoque += item.Qtd;

                    item.DeletedAt = now;
                }
            }

            if (recebimento != null)
            {
                notificacao.Create($"Venda no Valor: {recebimento.Valor} Cancelada", NotificacaoTipo.Delete);
                recebimento.DeletedAt = now;
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Venda Deletada Com Sucesso e Estoque Estornado!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro interno ao deletar a venda" });
        }
    }
}