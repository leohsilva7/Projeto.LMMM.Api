using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Extensions;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using Projeto.LMMM.Api.Models.DTOs.Pagination;

namespace Projeto.LMMM.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PedidosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PedidosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<Venda>>> GetVendas([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<ListVendasDto>? vendas = _context.Vendas
                .Include(v => v.ProdutosVendas)
                .Include(v => v.Cliente)
                .Select(v => new ListVendasDto
                {
                    DataHora = v.DataHora,
                    Valor = v.Valor,
                    NomeCliente = v.Cliente.Nome,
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
                    Status = v.Status,
                });
            PagedResponse<ListVendasDto>? response = await vendas.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<Venda>> GetVendaById(int id)
        {
            Venda? venda = await _context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (venda == null)
            {
                return NotFound();
            }
            ListVendasDto? vendaResponse = new ListVendasDto
            {
                NomeCliente = venda.Cliente.Nome,
                DataHora = venda.DataHora,
                Valor = venda.Valor,
                ProdutosVendas = venda.ProdutosVendas
                .Select(pv => new ProdutosVendaDto
                {
                    ProdutoId = pv.ProdutoId,
                    NomeCliente = venda.Cliente.Nome,
                    DataHora = pv.DataHora,
                    ValorUn = pv.ValorUn,
                    Qtd = pv.Qtd,
                    CreatedAt = pv.CreatedAt
                }).ToList(),
                CreatedAt = venda.CreatedAt,
                Status = venda.Status,
            };
            return StatusCode(200, new { vendaResponse });
        }
        [HttpPost]
        public async Task<IActionResult> CreateVenda(VendaDto dto)
        {
            Parceiro? parceiro = await _context.Parceiros
                .FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
            if (parceiro == null || !parceiro.Ativo)
            {
                return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });
            }
            if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            {
                return BadRequest(new { message = "A venda deve possuir pelo menos um produto" });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                List<int> produtoIdDto = dto.ProdutosVenda.Select(pv => pv.ProdutoId).Distinct().ToList();

                int produtoIdDB = await _context.Produtos
                    .Where(p => produtoIdDto.Contains(p.Id))
                    .CountAsync();

                var produtos = await _context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id IN ({string.Join(",", produtoIdDto)})")
                    .ToDictionaryAsync(p => p.Id);

                decimal totalVenda = 0;
                DateTime agora = DateTime.Now;

                List<ProdutosVenda> itens = new List<ProdutosVenda>();

                foreach (var itemDto in dto.ProdutosVenda)
                {
                    if (!produtos.TryGetValue(itemDto.ProdutoId, out var produto))
                    {
                        return BadRequest(new { message = $"Produto ID {itemDto.ProdutoId} não encontrado" });
                    }
                    if (produto.QtdEstoque < itemDto.Qtd)
                    {
                        return BadRequest(new { message = $"Estoque Insuficiente para o Produto {produto.Nome}. Atual: {produto.QtdEstoque}" });
                    }
                    produto.QtdEstoque -= itemDto.Qtd;

                    var subtotal = itemDto.Qtd * itemDto.ValorUn;
                    totalVenda += subtotal;

                    itens.Add(new ProdutosVenda
                    {
                        ProdutoId = itemDto.ProdutoId,
                        DataHora = agora,
                        Qtd = itemDto.Qtd,
                        ValorUn = itemDto.ValorUn,
                        CreatedAt = agora
                    });
                }

                Venda newVenda = new Venda
                {
                    DataHora = agora,
                    ParceiroId = dto.ParceiroId,
                    Valor = totalVenda,
                    ProdutosVendas = itens,
                    CreatedAt = agora,
                    Status = VendaStatus.Pendente
                };

                _context.Vendas.Add(newVenda);
                await _context.SaveChangesAsync();

                Recebimento newRecebimento = new Recebimento
                {
                    VendaId = newVenda.Id,
                    Valor = newVenda.Valor,
                    Descricao = $"Recebimento referente a venda do cliente {newVenda.Cliente.Nome}",
                    DataRecebimento = agora,
                    CreatedAt = agora,
                };

                _context.Recebimentos.Add(newRecebimento);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return StatusCode(201, new { message = "Venda Adicionada Com Sucesso!" });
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
            Parceiro? parceiro = await _context.Parceiros
                .FirstOrDefaultAsync(p => p.Id == dto.ParceiroId);
            if (parceiro == null || !parceiro.Ativo)
            {
                return NotFound(new { message = "Cliente não Encontrado ou Desvinculado" });
            }
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                Venda? venda = await _context.Vendas
                    .FromSqlInterpolated($"SELECT * FROM Vendas WITH (UPDLOCK) WHERE Id = {id}")
                    .Include(v => v.ProdutosVendas)
                    .Include(v => v.Cliente)
                    .FirstOrDefaultAsync();

                if (venda == null) return NotFound(new { message = "Venda Não Encontrada" });
                if (venda.Status == VendaStatus.Concluida) return StatusCode(400, new { message = "Você Não Pode Alterar uma Venda Concluída" });

                List<int>? idsAntigos = venda.ProdutosVendas?.Select(pv => pv.ProdutoId).ToList();
                List<int>? idsNovos = dto.ProdutosVenda?.Select(pv => pv.ProdutoId).ToList() ?? new List<int>();
                List<int>? todosIds = idsAntigos?.Union(idsNovos).Distinct().ToList();

                var produtosDb = await _context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id IN ({string.Join(",", todosIds)})")
                    .ToDictionaryAsync(p => p.Id);

                foreach (var item in venda.ProdutosVendas)
                {
                    if (produtosDb.TryGetValue(item.ProdutoId, out var produto))
                    {
                        produto.QtdEstoque += item.Qtd;
                    }
                }

                _context.ProdutosVendas.RemoveRange(venda.ProdutosVendas);

                decimal novoTotal = 0;
                var novosItens = new List<ProdutosVenda>();
                DateTime agora = DateTime.Now;

                if (dto.ProdutosVenda != null)
                {
                    foreach (var itemDto in dto.ProdutosVenda)
                    {
                        if (!produtosDb.TryGetValue(itemDto.ProdutoId, out var produto))
                        {
                            return BadRequest($"Produto {itemDto.ProdutoId} Não Existe");
                        }
                        if (produto.QtdEstoque < itemDto.Qtd)
                        {
                            return BadRequest($"Estoque Insuficiente para o Produto: {produto.Nome}. Atual: {produto.QtdEstoque}");
                        }
                        produto.QtdEstoque -= itemDto.Qtd;
                        novoTotal += itemDto.Qtd * itemDto.ValorUn;

                        novosItens.Add(new ProdutosVenda
                        {
                            ProdutoId = itemDto.ProdutoId,
                            DataHora = agora,
                            Qtd = itemDto.Qtd,
                            ValorUn = itemDto.ValorUn,
                            CreatedAt = agora
                        });
                    }
                }
                venda.ParceiroId = dto.ParceiroId;
                venda.Valor = novoTotal;
                venda.ProdutosVendas = novosItens;
                venda.Status = dto.Status;

                Recebimento? recebimento = await _context.Recebimentos.FirstOrDefaultAsync(r => r.VendaId == venda.Id);
                if (recebimento != null)
                {
                    recebimento.Valor = novoTotal;
                    recebimento.Descricao = $"Recebimento referente a venda do cliente {venda.Cliente.Nome}";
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
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var venda = await _context.Vendas.FindAsync(id);
                if (venda == null) return NotFound();

                var produtosVenda = await _context.ProdutosVendas
                    .Where(pv => pv.VendaId == venda.Id)
                    .ToListAsync();

                var recebimento = await _context.Recebimentos
                    .FirstOrDefaultAsync(r => r.VendaId == venda.Id);

                DateTime now = DateTime.Now;

                venda.Status = VendaStatus.Cancelada;
                venda.DeletedAt = now;

                // Marca todos os itens como deletados
                foreach (var item in produtosVenda)
                {
                    item.DeletedAt = now;
                }

                // Aplica soft delete no financeiro também
                if (recebimento != null)
                {
                    recebimento.DeletedAt = now;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Venda Deletada Com Sucesso!" });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Ocorreu um erro ao deletar a venda" });
            }
        }
    }
}