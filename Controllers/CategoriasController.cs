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
public class CategoriasController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoriaDto>>> GetCategorias([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var categorias = context.Categorias
            .AsNoTracking()
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nome = c.Nome,
                CreatedAt = c.CreatedAt
            });
        var response = await categorias.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/api/Categorias/opcoes")]
    public async Task<IActionResult> GetOpcoes([FromQuery] string? query)
    {
        var queryable = context.Categorias.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
            queryable = queryable.Where(c => EF.Functions.Like(c.Nome, $"%{query}%"));

        var categorias = await queryable
            .OrderBy(c => c.Nome)
            .Take(25)
            .Select(c => new { c.Id, c.Nome })
            .ToListAsync();

        return Ok(new { categorias });
    }

    [HttpGet("/api/Categorias/resumo")]
    public async Task<ActionResult> GetResumo([FromQuery] int year, [FromQuery] int month, [FromQuery] int day)
    {
        if (!DateTime.TryParse($"{year}-{month}-{day}", out var targetDate))
            return BadRequest(new { Message = "A data fornecida é inválida." });
        var dateFim = targetDate.AddDays(1);
        var dateInicio = dateFim.AddDays(-30);

        var totalCategorias = await context.Categorias
            .AsNoTracking()
            .CountAsync();

        var categoriasRecentes = await context.Categorias
            .AsNoTracking()
            .Where(c => c.CreatedAt >= dateInicio && c.CreatedAt < dateFim)
            .CountAsync();

        return Ok(new { dateInicio, dateFim, totalCategorias, categoriasRecentes });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoriaDto>> GetCategoriaById(int id)
    {
        var categoria = await context.Categorias.FindAsync(id);
        if (categoria == null) return NotFound();
        var categoriaDto = new CategoriaDto
        {
            Id = categoria.Id,
            Nome = categoria.Nome,
            CreatedAt = categoria.CreatedAt
        };
        return StatusCode(200, new { categoriaDto });
    }

    [HttpPost]
    public async Task<ActionResult> CreateCategoria(CategoriaDto categoriaDto)
    {
        if (await context.Categorias.AnyAsync(categoria => categoria.Nome == categoriaDto.Nome))
            return BadRequest(new { message = "Já  existe uma categoria com esse nome" });
        var categoria = new Categoria
        {
            Nome = categoriaDto.Nome,
            CreatedAt = DateTime.Now
        };
        context.Categorias.Add(categoria);
        await context.SaveChangesAsync();
        return StatusCode(201, new { Message = "Categoria criada com sucesso!" });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> UpdateCategoria(int id, CategoriaDto categoriaDto)
    {
        var categoria = await context.Categorias.FindAsync(id);
        if (categoria == null) return NotFound();
        categoria.Nome = categoriaDto.Nome;
        await context.SaveChangesAsync();
        return StatusCode(200, new { Message = "Categoria atualizada com sucesso!" });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteCategoria(int id)
    {
        var categoria = await context.Categorias.FindAsync(id);
        if (categoria == null) return NotFound();
        categoria.DeletedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return StatusCode(200, new { Message = "Categoria deletada com sucesso!" });
    }
}