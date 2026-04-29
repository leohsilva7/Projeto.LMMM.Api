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
    public class EstoquesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public EstoquesController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<EntradaDto>>> GetEntradas()
        {
            List<EntradaDto>? entradas = await _context.Entradas
                .Include(e => e.Produto)
                .Include(e => e.Fornecedor)
                .Select(e => new EntradaDto
                {
                    NomeProduto = e.Produto.Nome,
                    NomeFornecedor = e.Fornecedor.Nome,
                    DataHora = e.DataHora,
                    Qtd = e.Qtd,
                    Valor = e.Valor,
                    Motivo = e.Motivo,
                    Tipo = e.Saida ? "Saída" : "Entrada",
                })
                .ToListAsync();
            return StatusCode(200, new { entradas });
        }
        [HttpPost]
        public async Task<IActionResult> CreateEntrada (CriarEntradaDto dto)
        {
            Produto? produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            Parceiro? parceiro = await _context.Parceiros.FindAsync(dto.FornecedorId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto não encontrado" });
            }
            if (parceiro == null)
            {
                return StatusCode(404, new { message = "Fornecedor não encontrado" });
            }
            Entrada entrada = new Entrada
            {
                ProdutoId = dto.ProdutoId,
                FornecedorId = dto.FornecedorId,
                DataHora = dto.DataHora,
                Qtd = dto.Qtd,
                Valor = dto.Valor,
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
            Parceiro? parceiro = await _context.Parceiros.FindAsync(dto.FornecedorId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto não encontrado" });
            }
            if (parceiro == null)
            {
                return StatusCode(404, new { message = "Fornecedor não encontrado" });
            }
            int qtdAnterior = entrada.Qtd;
            entrada.ProdutoId = dto.ProdutoId;
            entrada.FornecedorId = dto.FornecedorId;
            entrada.DataHora = dto.DataHora;
            entrada.Qtd = dto.Qtd;
            entrada.Valor = dto.Valor;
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
        [HttpPost("/saida")]
        public async Task<IActionResult> CreateSaida(CriarEntradaDto dto)
        {
            Produto? produto = await _context.Produtos.FindAsync(dto.ProdutoId);
            Parceiro? parceiro = await _context.Parceiros.FindAsync(dto.FornecedorId);
            if (produto == null)
            {
                return StatusCode(404, new { message = "Produto não encontrado" });
            }
            if (parceiro == null)
            {
                return StatusCode(404, new { message = "Fornecedor não encontrado" });
            }
            if (produto.QtdEstoque < dto.Qtd)
            {
                return StatusCode(400, new { message = "Quantidade em estoque insuficiente" });
            }
            Entrada saida = new Entrada
            {
                ProdutoId = dto.ProdutoId,
                FornecedorId = dto.FornecedorId,
                DataHora = dto.DataHora,
                Qtd = dto.Qtd,
                Valor = dto.Valor,
                Saida = true,
                Motivo = dto.Motivo,
            };
            produto.QtdEstoque -= dto.Qtd;
            _context.Produtos.Update(produto);
            _context.Entradas.Add(saida);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Saída criada com sucesso" });
        }
    }
}
