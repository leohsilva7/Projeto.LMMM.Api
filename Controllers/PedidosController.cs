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
    public class PedidosController : ControllerBase
    {
        private readonly AppDbContext _context;
        
        public PedidosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<Venda>>> GetVendas()
        {
            var venda =  await _context.Vendas
                .Include(v => v.ProdutosVendas)
                .Select(v => new Venda
                {
                    DataHora = v.DataHora,
                    NomeCliente = v.NomeCliente,
                    ProdutosVendas = v.ProdutosVendas,
                    Valor = v.Valor,
                }).ToListAsync();
            return StatusCode(200, new { venda });
        }
        [HttpPost]
        public async Task<IActionResult> CreateVenda(CriarProdutosVendaDto dto)
        {
            var produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            if (produto == null) 
            {
                return StatusCode(404, new { message = "Produto Não Encontrado" });
            }
            if (produto.QtdEstoque < dto.Qtd)
            {
                return StatusCode(400, new { message = "Não Tem Estoque Suficiente", Estoque = produto.QtdEstoque });
            }
            var venda = new Venda
            {
                DataHora = DateTime.Now,
                NomeCliente = dto.NomeCliente,
                Valor = dto.Qtd * dto.ValorUn,
            };
            _context.Vendas.Add(venda);
            await _context.SaveChangesAsync();
            var produtosVenda = new ProdutosVenda
            {
                ProdutoId = dto.ProdutoId,
                VendaId = venda.Id,
                ValorUn = dto.ValorUn,
                Qtd = dto.Qtd,
                DataHora = DateTime.Now
            };
            _context.ProdutosVendas.Add(produtosVenda);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Venda Adicionada Com Sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVenda(int id, CriarProdutosVendaDto dto)
        {
            var venda = await _context.Vendas.FindAsync(id);
            if (venda == null)
            {
                return NotFound();
            }
            var produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto Não Encontrado" });
            }
            if (produto.QtdEstoque < dto.Qtd)
            {
                return StatusCode(400, new { message = "Não Tem Estoque Suficiente", Estoque = produto.QtdEstoque });
            }
            var produtosVenda = await _context.ProdutosVendas.Where(pv => pv.VendaId == venda.Id).FirstAsync();
            venda.DataHora = DateTime.Now;
            venda.NomeCliente = dto.NomeCliente;
            venda.Valor = dto.Qtd * dto.ValorUn;

            produtosVenda.ProdutoId = dto.ProdutoId;
            produtosVenda.VendaId = venda.Id;
            produtosVenda.DataHora = DateTime.Now;
            produtosVenda.Qtd = dto.Qtd;
            produtosVenda.ValorUn = dto.ValorUn;

            _context.Vendas.Update(venda);
            _context.ProdutosVendas.Update(produtosVenda);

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