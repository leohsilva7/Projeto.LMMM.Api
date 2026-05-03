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
    public class EstoquesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public EstoquesController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<EntradaDto>>> GetEntradas([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

            IQueryable<EntradaDto>? entradas = _context.Entradas
                .Include(e => e.Produto)
                .Select(e => new EntradaDto
                {
                    NomeProduto = e.Produto.Nome,
                    NomeFornecedor = e.Produto.Fornecedor.Nome,
                    DataHora = e.DataHora,
                    Qtd = e.Qtd,
                    Valor = e.Valor,
                    Saida = e.Saida,
                    Motivo = e.Motivo
                });
            PagedResponse<EntradaDto>? response = await entradas.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpPost]
        public async Task<IActionResult> CreateEntrada(CriarEntradaDto dto)
        {
            Produto? produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto não encontrado" });
            }
            Entrada entrada = new Entrada
            {
                ProdutoId = dto.ProdutoId,
                DataHora = dto.DataHora,
                Qtd = dto.Qtd,
                Valor = dto.Valor,
                Saida = dto.Saida,
                Motivo = dto.Motivo
            };
            produto.QtdEstoque += dto.Qtd;
            _context.Produtos.Update(produto);
            _context.Entradas.Add(entrada);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Entrada criada com sucesso" });
        }
        [HttpPut]
        public async Task<IActionResult> UpdateEntrada(int id, CriarEntradaDto dto)
        {
            Entrada? entrada = await _context.Entradas.FindAsync(id);
            if (entrada == null)
            {
                return StatusCode(404, new { message = "Entrada não encontrada" });
            }
            Produto? produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto não encontrado" });
            }
            int qtdAnterior = entrada.Qtd;
            entrada.ProdutoId = dto.ProdutoId;
            entrada.DataHora = dto.DataHora;
            entrada.Qtd = dto.Qtd;
            entrada.Valor = dto.Valor;
            entrada.Motivo = dto.Motivo;

            produto.QtdEstoque += (dto.Qtd - qtdAnterior);
            _context.Produtos.Update(produto);
            _context.Entradas.Update(entrada);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Entrada atualizada com sucesso" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEntrada(int id)
        {
            Entrada? entrada = await _context.Entradas.FindAsync(id);
            if (entrada == null)
            {
                return StatusCode(404, new { message = "Entrada não encontrada" });
            }
            Produto? produto = await _context.Produtos.FindAsync(entrada.ProdutoId);
            if (produto != null)
            {
                produto.QtdEstoque -= entrada.Qtd;
                _context.Produtos.Update(produto);
            }
            _context.Entradas.Remove(entrada);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Entrada deletada com sucesso" });
        }
    }
}
