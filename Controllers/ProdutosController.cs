using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Extensions;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using Projeto.LMMM.Api.Models.DTOs.Pagination;

namespace Projeto.LMMM.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ProdutosController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProdutoDto>>> GetAll([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var produtos = context.Produtos
            .AsNoTracking()
            .Select(p => new ProdutoDto
            {
                Id = p.Id,
                Nome = p.Nome,
                NomeFornecedor = p.Fornecedor.Nome,
                Codigo = p.Codigo,
                EstoqueMax = p.EstoqueMax,
                EstoqueMin = p.EstoqueMin,
                Valor = p.Valor,
                Marca = p.Marca,
                QtdEstoque = p.QtdEstoque,
                Categoria = p.Categoria.Nome,
                Ativo = p.Ativo
            });
        var response = await produtos.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/api/Produtos/opcoes")]
    public async Task<IActionResult> GetOpcoes([FromQuery] string? query)
    {
        var queryable = context.Produtos
            .AsNoTracking();
        if (!string.IsNullOrEmpty(query)) queryable = queryable.Where(p => p.Nome.Contains(query));

        var produtos = await queryable
            .Where(p => p.Ativo)
            .OrderBy(p => p.Nome)
            .Take(25)
            .Select(p => new { p.Id, p.Nome })
            .ToListAsync();
        return Ok(produtos);
    }

    [HttpGet("/api/Produtos/resumo")]
    public async Task<ActionResult> GetResumo()
    {
        var totalProdutos = await context.Produtos
            .AsNoTracking()
            .CountAsync();
        var produtosAtivos = await context.Produtos
            .AsNoTracking()
            .Where(p => p.Ativo)
            .CountAsync();
        var estoqueBaixo = await context.Produtos
            .AsNoTracking()
            .Where(p => p.QtdEstoque < p.EstoqueMin)
            .CountAsync();
        var valorEstoque = await context.Produtos
            .AsNoTracking()
            .SumAsync(p => p.Valor * p.QtdEstoque);
        return Ok(new { totalProdutos, estoqueBaixo, produtosAtivos, valorEstoque });
    }

    [HttpGet("/api/Produtos/estoque-critico")]
    public async Task<ActionResult> GetProdutosEstoqueCritico()
    {
        var estoqueCritico = await context.Produtos
            .AsNoTracking()
            .Where(p => p.QtdEstoque <= p.EstoqueMin)
            .CountAsync();
        return StatusCode(200, new { estoqueCritico });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProdutoDto>> GetProdutoById(int id)
    {
        var produto = await context.Produtos
            .AsNoTracking()
            .Include(p => p.Fornecedor)
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (produto == null) return NotFound();
        var produtoDto = new ProdutoDto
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
            Ativo = produto.Ativo
        };
        return StatusCode(200, new { produtoDto });
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduto(CriarProdutoDto produto)
    {
        var parceiro = await context.Parceiros.FindAsync(produto.FornecedorId);
        if (parceiro == null) return StatusCode(404, new { message = "Fornecedor Não Encontrado" });
        if (!parceiro.Fornecedor)
            return StatusCode(400, new { message = "Você Não Pode Atribuir o Fornecedor de um Produto a um Cliente" });
        if (await context.Produtos.AnyAsync(p => p.Codigo == produto.Codigo))
            return BadRequest(new { message = "Já Existe um Produto com Esse Código." });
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
            CreatedAt = DateTime.Now
        };
        context.Add(newProduto);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Produto Criado Com Sucesso" });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduto(int id, CriarProdutoDto dto)
    {
        var produto = await context.Produtos.FindAsync(id);
        if (produto == null) return NotFound();
        if (!produto.Ativo) return StatusCode(400, new { message = "Você não Pode Atualizar Um Produto Desativado" });
        var parceiro = await context.Parceiros.FindAsync(produto.FornecedorId);
        if (parceiro == null) return StatusCode(404, new { message = "Fornecedor Não Encontrado" });
        if (!parceiro.Fornecedor)
            return StatusCode(400, new { message = "Você Não Pode Atribuir o Fornecedor de um Produto a um Cliente" });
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

        context.Produtos.Update(produto);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Produto Atualizado com Sucesso" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduto(int id)
    {
        var produto = await context.Produtos.FindAsync(id);
        if (produto == null) return NotFound();
        produto.DeletedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Produto Deletado com Sucesso" });
    }
}