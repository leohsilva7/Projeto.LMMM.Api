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
    public class ProdutosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProdutosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
          public async Task<ActionResult<List<ProdutoDto>>> getAll()
        {
            var produtos = await _context.Produtos
                .Select(p => new ProdutoDto
                {
                    Nome = p.Nome,
                    NomeFornecedor = p.Fornecedor.Nome,
                    Descricao = p.Descricao,
                    Codigo = p.Codigo,
                    EstoqueMax = p.EstoqueMax,
                    EstoqueMin = p.EstoqueMin,
                    Valor = p.Valor,
                    Marca = p.Marca,
                    QtdEstoque = p.QtdEstoque,
                    Categoria = p.Categoria,
                }).ToListAsync();
            return StatusCode(200, new { produtos });
        }
        [HttpPost]
        public async Task<IActionResult> CreateProduto (CriarProdutoDto produto)
        {
            var newProduto = new Produto
            {
                Nome = produto.Nome,
                FornecedorId = produto.FornecedorId,
                Descricao = produto.Descricao,
                Codigo = produto.Codigo,
                EstoqueMax = produto.EstoqueMax,
                EstoqueMin= produto.EstoqueMin,
                Valor = produto.Valor,
                Marca = produto.Marca,
                QtdEstoque= produto.QtdEstoque,
                Categoria = produto.Categoria,
            };
            _context.Add(newProduto);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Produto Criado Com Sucesso" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduto (int id, CriarProdutoDto dto)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null)
            {
                return NotFound();
            }
            produto.Nome = dto.Nome;
            produto.FornecedorId = dto.FornecedorId;
            produto.Codigo = dto.Codigo;
            produto.Descricao = dto.Descricao;
            produto.Valor = dto.Valor;
            produto.EstoqueMin = dto.EstoqueMin;
            produto.EstoqueMax = dto.EstoqueMax;
            produto.QtdEstoque = dto.QtdEstoque;
            produto.Marca = dto.Marca;
            produto.Categoria  = dto.Categoria;

            _context.Produtos.Update(produto);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Produto Atualizado com Sucesso" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduto(int id)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null)
            {
                return NotFound();
            }
            _context.Produtos.Remove(produto);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Produto Deletado com Sucesso" });
        }
    }
}