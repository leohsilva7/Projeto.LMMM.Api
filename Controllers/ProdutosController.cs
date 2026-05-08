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
    public class ProdutosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProdutosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<ProdutoDto>>> getAll([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<ProdutoDto>? produtos = _context.Produtos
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
                    Categoria = p.Categoria.Nome,
                    Ativo = p.Ativo,
                });
            PagedResponse<ProdutoDto> response = await produtos.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<ProdutoDto>> getById(int id)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null)
            {
                return NotFound();
            }
            ProdutoDto produtoDto = new ProdutoDto
            {
                Nome = produto.Nome,
                NomeFornecedor = produto.Fornecedor.Nome,
                Descricao = produto.Descricao,
                Codigo = produto.Codigo,
                EstoqueMax = produto.EstoqueMax,
                EstoqueMin = produto.EstoqueMin,
                Valor = produto.Valor,
                Marca = produto.Marca,
                QtdEstoque = produto.QtdEstoque,
                Categoria = produto.Categoria.Nome,
                Ativo = produto.Ativo,
            };
            return StatusCode(200, new { produtoDto });
        }
        [HttpPost]
        public async Task<IActionResult> CreateProduto(CriarProdutoDto produto)
        {
            Parceiro? parceiro = await _context.Parceiros.FindAsync(produto.FornecedorId);
            if (parceiro == null)
            {
                return StatusCode(404, new { message = "Fornecedor Não Encontrado" });
            }
            if (!parceiro.Fornecedor)
            {
                return StatusCode(400, new { message = "Você Não Pode Atribuir o Fornecedor de um Produto a um Cliente" });
            }
            var newProduto = new Produto
            {
                Nome = produto.Nome,
                FornecedorId = produto.FornecedorId,
                Descricao = produto.Descricao,
                Codigo = produto.Codigo,
                EstoqueMax = produto.EstoqueMax,
                EstoqueMin = produto.EstoqueMin,
                Valor = produto.Valor,
                Marca = produto.Marca,
                QtdEstoque = produto.QtdEstoque,
                CategoriaId = produto.CategoriaId,
                Ativo = produto.Ativo,
                CreatedAt = DateTime.Now,
            };
            _context.Add(newProduto);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Produto Criado Com Sucesso" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduto(int id, CriarProdutoDto dto)
        {
            var produto = await _context.Produtos.FindAsync(id);
            if (produto == null)
            {
                return NotFound();
            }
            if (!produto.Ativo)
            {
                return StatusCode(400, new { message = "Você não Pode Atualizar Um Produto Desativado" });
            }
            Parceiro? parceiro = await _context.Parceiros.FindAsync(produto.FornecedorId);
            if (parceiro == null)
            {
                return StatusCode(404, new { message = "Fornecedor Não Encontrado" });
            }
            if (!parceiro.Fornecedor)
            {
                return StatusCode(400, new { message = "Você Não Pode Atribuir o Fornecedor de um Produto a um Cliente" });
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
            produto.CategoriaId = dto.CategoriaId;
            produto.Ativo = dto.Ativo;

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
            produto.DeletedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Produto Deletado com Sucesso" });
        }
    }
}