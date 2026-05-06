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
                .Select(v => new ListVendasDto
                {
                    DataHora = v.DataHora,
                    Valor = v.Valor,
                    NomeCliente = v.NomeCliente,
                    ProdutosVendas = v.ProdutosVendas
                    .Select(pv => new ProdutosVendaDto
                    {
                        ProdutoId = pv.ProdutoId,
                        NomeCliente = v.NomeCliente,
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
                NomeCliente = venda.NomeCliente,
                DataHora = venda.DataHora,
                Valor = venda.Valor,
                ProdutosVendas = venda.ProdutosVendas
                .Select(pv => new ProdutosVendaDto
                {
                    ProdutoId = pv.ProdutoId,
                    NomeCliente = venda.NomeCliente,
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

                if (produtoIdDB != produtoIdDto.Count)
                {
                    return BadRequest(new { message = "Um ou mais produtos não existem" });
                }

                DateTime agora = DateTime.Now;

                List<ProdutosVenda> itens = dto.ProdutosVenda.Select(pv => new ProdutosVenda
                {
                    ProdutoId = pv.ProdutoId,
                    DataHora = agora,
                    Qtd = pv.Qtd,
                    ValorUn = pv.ValorUn,
                    CreatedAt = agora,
                }).ToList();

                Venda newVenda = new Venda
                {
                    DataHora = agora,
                    NomeCliente = dto.NomeCliente,
                    Valor = itens.Sum(i => i.Qtd * i.ValorUn),
                    ProdutosVendas = itens,
                    CreatedAt = agora,
                    Status = VendaStatus.Pendente
                };

                _context.Vendas.Add(newVenda);
                await _context.SaveChangesAsync(); // Salva para gerar o newVenda.Id

                Recebimento newRecebimento = new Recebimento
                {
                    VendaId = newVenda.Id,
                    Valor = newVenda.Valor,
                    Descricao = $"Recebimento referente a venda do cliente {newVenda.NomeCliente}",
                    DataRecebimento = agora,
                    CreatedAt = agora,
                };

                // CORREÇÃO: Faltou Adicionar e Salvar o Recebimento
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
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // CORREÇÃO: Mover as leituras para dentro da transação com UPDLOCK
                Venda? venda = await _context.Vendas
                    .FromSqlInterpolated($"SELECT * FROM Vendas WITH (UPDLOCK) WHERE Id = {id}")
                    .Include(v => v.ProdutosVendas)
                    .FirstOrDefaultAsync();

                if (venda == null) return NotFound(new { message = "Venda Não Encontrada" });

                Recebimento? recebimento = await _context.Recebimentos
                    .FirstOrDefaultAsync(r => r.VendaId == venda.Id);

                if (recebimento == null) return NotFound(new { message = "Conta a Receber Não Encontrada" });

                venda.NomeCliente = dto.NomeCliente;
                venda.DataHora = DateTime.Now;
                venda.Valor = dto.ProdutosVenda?.Sum(pv => pv.Qtd * pv.ValorUn) ?? venda.Valor;
                venda.Status = dto.Status;

                // CORREÇÃO: Limpeza segura de itens antigos (Soft Delete ou Hard Delete dependendo da sua regra)
                if (dto.ProdutosVenda != null)
                {
                    _context.ProdutosVendas.RemoveRange(venda.ProdutosVendas);

                    venda.ProdutosVendas = dto.ProdutosVenda.Select(pv => new ProdutosVenda
                    {
                        ProdutoId = pv.ProdutoId,
                        DataHora = DateTime.Now,
                        Qtd = pv.Qtd,
                        ValorUn = pv.ValorUn
                    }).ToList();
                }

                _context.Vendas.Update(venda);

                recebimento.Valor = venda.Valor;
                recebimento.Descricao = $"Recebimento referente a venda do cliente {venda.NomeCliente}";
                _context.Recebimentos.Update(recebimento);

                // CORREÇÃO: Faltou esse SaveChanges antes do Commit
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
            // CORREÇÃO: Adicionada a transação para o Delete
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var venda = await _context.Vendas.FindAsync(id);
                if (venda == null) return NotFound();

                // CORREÇÃO: ToListAsync() para pegar TODOS os produtos da venda
                var produtosVenda = await _context.ProdutosVendas
                    .Where(pv => pv.VendaId == venda.Id)
                    .ToListAsync();

                var recebimento = await _context.Recebimentos
                    .FirstOrDefaultAsync(r => r.VendaId == venda.Id);

                DateTime now = DateTime.Now;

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