#nullable enable
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Extensions;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using Projeto.LMMM.Api.Models.DTOs.Pagination;
using System.Data;

namespace Projeto.LMMM.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class PedidosController(AppDbContext context) : ControllerBase
{
    private readonly AppDbContext _context = context;

    [HttpGet]
    public async Task<ActionResult<PagedResponse<ListVendasDto>>> GetVendas([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

        var query = _context.Vendas
            .AsNoTracking()
            .Select(v => new ListVendasDto
            {
                DataHora = v.DataHora,
                Valor = v.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn),
                NomeCliente = v.Cliente.Nome,
                CreatedAt = v.CreatedAt,
                Status = v.Status
            });

        var response = await query.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return Ok(response);
    }
    [HttpGet("/resumo")]
    public async Task<ActionResult> GetVendasResumo([FromQuery] int year, [FromQuery] int month, [FromQuery] int day)
    {
        DateTime? dateInicio = new DateTime(year, month, day);
        DateTime? dateFim = dateInicio.Value.AddDays(1);
        var resumo = await _context.Vendas
            .AsNoTracking()
            .Where(v => v.DataHora >= dateInicio && v.DataHora < dateFim)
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
    [HttpGet("{id}")]
    public async Task<ActionResult<ListVendasDto>> GetVendaById(int id)
    {
        // Projeção limpa. Não há necessidade de .Include() redundantes quando usamos o .Select()
        var vendaResponse = await _context.Vendas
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
    public async Task<IActionResult> CreateVenda(VendaDto dto)
    {
        var parceiro = await _context.Parceiros.FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
        if (parceiro == null || !parceiro.Ativo)
            return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });

        if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            return BadRequest(new { message = "A venda deve possuir pelo menos um produto" });

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var produtoIdDto = dto.ProdutosVenda.Select(pv => pv.ProdutoId).Distinct().ToList();

            var produtos = await _context.Produtos
                .Where(p => produtoIdDto.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            var agora = DateTime.UtcNow;
            var itens = new List<ProdutosVenda>();

            foreach (var itemDto in dto.ProdutosVenda)
            {
                if (!produtos.TryGetValue(itemDto.ProdutoId, out var produto))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Produto ID {itemDto.ProdutoId} não encontrado" });
                }

                if (produto.QtdEstoque < itemDto.Qtd)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Estoque Insuficiente para o Produto {produto.Nome}. Atual: {produto.QtdEstoque}" });
                }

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

            _context.Vendas.Add(newVenda);
            await _context.SaveChangesAsync();

            var newRecebimento = new Recebimento
            {
                VendaId = newVenda.Id,
                Valor = newVenda.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn),
                Descricao = $"Recebimento referente a venda do cliente {parceiro.Nome}",
                DataRecebimento = agora,
                CreatedAt = agora
            };

            _context.Recebimentos.Add(newRecebimento);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
            return CreatedAtAction(nameof(GetVendaById), new { id = newVenda.Id }, new { message = "Venda Adicionada Com Sucesso!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro ao criar a venda" });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateVenda(int id, AtualizarVendaDto dto)
    {
        var parceiro = await _context.Parceiros.FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
        if (parceiro == null || !parceiro.Ativo)
            return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });

        if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            return BadRequest(new { message = "A venda deve possuir pelo menos um produto" });

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var venda = await _context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venda == null) return NotFound(new { message = "Venda Não Encontrada" });

            if (venda.Status == VendaStatus.Concluida)
            {
                await transaction.RollbackAsync();
                return BadRequest(new { message = "Você Não Pode Alterar uma Venda Concluída" });
            }

            // Agrupa IDs antigos e novos para buscar tudo em um único Round-trip ao banco
            var idsAntigos = venda.ProdutosVendas?.Select(pv => pv.ProdutoId).ToList() ?? new List<int>();
            var idsNovos = dto.ProdutosVenda.Select(pv => pv.ProdutoId).ToList();
            var todosIds = idsAntigos.Union(idsNovos).Distinct().ToList();

            var produtosDb = await _context.Produtos
                .Where(p => todosIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            // 1. Devolve o estoque dos itens antigos antes de removê-los
            foreach (var item in venda.ProdutosVendas ?? Enumerable.Empty<ProdutosVenda>())
            {
                if (produtosDb.TryGetValue(item.ProdutoId, out var produto))
                    produto.QtdEstoque += item.Qtd;
            }

            // 2. Remove a relação antiga do banco
            if (venda.ProdutosVendas != null)
                _context.ProdutosVendas.RemoveRange(venda.ProdutosVendas);

            // 3. Processa e valida os novos itens da atualização
            var novosItens = new List<ProdutosVenda>();
            var agora = DateTime.UtcNow;

            foreach (var itemDto in dto.ProdutosVenda)
            {
                if (!produtosDb.TryGetValue(itemDto.ProdutoId, out var produto))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Produto {itemDto.ProdutoId} Não Existe" });
                }

                if (produto.QtdEstoque < itemDto.Qtd)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"Estoque Insuficiente para o Produto: {produto.Nome}. Atual: {produto.QtdEstoque}" });
                }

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

            // 4. Atualiza os dados mestre da venda
            venda.ParceiroId = dto.ParceiroId;
            venda.ProdutosVendas = novosItens;
            venda.Status = dto.Status;

            // 5. Atualiza o financeiro correspondente de forma segura usando o nome mapeado do parceiro
            var recebimento = await _context.Recebimentos.FirstOrDefaultAsync(r => r.VendaId == venda.Id);
            if (recebimento != null)
            {
                recebimento.Valor = venda.ProdutosVendas.Sum(pv => pv.Qtd * pv.ValorUn);
                recebimento.Descricao = $"Recebimento referente a venda do cliente {parceiro.Nome}";
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Venda Atualizada Com Sucesso!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro ao atualizar a venda" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteVenda(int id)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var venda = await _context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (venda == null) return NotFound(new { message = "Venda não encontrada." });

            var recebimento = await _context.Recebimentos.FirstOrDefaultAsync(r => r.VendaId == venda.Id);
            var now = DateTime.UtcNow;

            venda.Status = VendaStatus.Cancelada;
            venda.DeletedAt = now;

            // Devolução automática do estoque ao aplicar o cancelamento/soft delete
            if (venda.ProdutosVendas != null && venda.ProdutosVendas.Any())
            {
                var produtoIds = venda.ProdutosVendas.Select(pv => pv.ProdutoId).ToList();
                var produtos = await _context.Produtos
                    .Where(p => produtoIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id);

                foreach (var item in venda.ProdutosVendas)
                {
                    if (produtos.TryGetValue(item.ProdutoId, out var produto))
                    {
                        produto.QtdEstoque += item.Qtd;
                    }
                    item.DeletedAt = now;
                }
            }

            if (recebimento != null) recebimento.DeletedAt = now;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Venda Deletada Com Sucesso e Estoque Estornado!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new { message = "Ocorreu um erro ao deletar a venda" });
        }
    }
}