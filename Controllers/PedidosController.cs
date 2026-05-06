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
                    ProdutosVendas = v.ProdutosVendas,
                });
            PagedResponse<ListVendasDto>? response = await vendas.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpPost]
        public async Task<IActionResult> CreateVenda(VendaDto dto)
        {
            if (dto.ProdutosVenda == null || !dto.ProdutosVenda.Any())
            {
                return StatusCode(400, new { message = "A vende deve possuir pelo menos um produto" });
            }
            // Extrai os IDs dos produtos do DTO
            List<int> produtoIdDto = dto.ProdutosVenda
                .Select(pv => pv.ProdutoId)
                .Distinct()
                .ToList();

            // Verifica se os IDs existem na tabela de Produtos
            int produtoIdDB = await _context.Produtos
                .Where(p => produtoIdDto.Contains(p.Id))
                .CountAsync();

            // Se a contagem for diferente, algum produto não existe e retorna um erro
            if (produtoIdDB != produtoIdDto.Count)
            {
                return StatusCode(400, new { message = "Um ou mais produtos não existem" });
            }

            List<ProdutosVenda>? itens = dto.ProdutosVenda?.Select(pv => new ProdutosVenda
            {
                ProdutoId = pv.ProdutoId,
                DataHora = DateTime.Now,
                Qtd = pv.Qtd,
                ValorUn = pv.ValorUn
            }).ToList() ?? new List<ProdutosVenda>();
            Venda newVenda = new Venda
            {
                DataHora = DateTime.Now,
                NomeCliente = dto.NomeCliente,
                Valor = itens.Sum(i => i.Qtd * i.ValorUn),
                ProdutosVendas = itens
            };
            _context.Vendas.Add(newVenda);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Venda Adicionada Com Sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVenda(int id, VendaDto dto)
        {
            Venda? venda = await _context.Vendas
                .Include(v => v.ProdutosVendas)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (venda == null)
            {
                return StatusCode(404, new { message = "Venda Não Encontrada" });
            }
            // Extrai os IDs dos produtos do DTO
            List<int> produtoIdDto = dto.ProdutosVenda
                .Select(pv => pv.ProdutoId)
                .Distinct()
                .ToList();

            // Verifica se os IDs existem na tabela de Produtos
            int produtoIdDB = await _context.Produtos
                .Where(p => produtoIdDto.Contains(p.Id))
                .CountAsync();

            // Se a contagem for diferente, algum produto não existe e retorna um erro
            if (produtoIdDB != produtoIdDto.Count)
            {
                return StatusCode(400, new { message = "Um ou mais produtos não existem" });
            }
            venda.NomeCliente = dto.NomeCliente;
            venda.DataHora = DateTime.Now;

            venda.ProdutosVendas?.Clear();
            if (dto.ProdutosVenda != null)
            {
                venda.ProdutosVendas = dto.ProdutosVenda.Select(pv => new ProdutosVenda
                {
                    ProdutoId = pv.ProdutoId,
                    DataHora = DateTime.Now,
                    Qtd = pv.Qtd,
                    ValorUn = pv.ValorUn
                }).ToList();
            }

            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Venda Atualizada Com Sucesso!" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVenda(int id)
        {
            var venda = await _context.Vendas.FindAsync(id);
            var produtosVenda = await _context.ProdutosVendas.Where(pv => pv.VendaId == venda.Id).FirstAsync();
            if (venda == null)
            {
                return NotFound();
            }
            _context.Vendas.Remove(venda);
            _context.ProdutosVendas.Remove(produtosVenda);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Venda Deletada Com Sucesso!" });
        }
    }
}