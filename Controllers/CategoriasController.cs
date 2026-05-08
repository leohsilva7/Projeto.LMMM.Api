using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public class CategoriasController : ControllerBase
    {
        private readonly AppDbContext _context;
        public CategoriasController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<CategoriaDto>>> GetCategorias([FromQuery]PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<CategoriaDto>? categorias =  _context.Categorias.Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nome = c.Nome,
                CreatedAt = c.CreatedAt,
            });
            PagedResponse<CategoriaDto> response = await categorias.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<CategoriaDto>> GetCategoriaById(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null)
            {
                return NotFound();
            }
            CategoriaDto categoriaDto = new CategoriaDto
            {
                Id = categoria.Id,
                Nome = categoria.Nome,
                CreatedAt = categoria.CreatedAt,
            };
            return StatusCode(200, new { categoriaDto });
        }
        [HttpPost]
        public async Task<ActionResult> CreateCategoria(CategoriaDto categoriaDto)
        {
            var categoria = new Categoria
            {
                Nome = categoriaDto.Nome,
                CreatedAt = DateTime.Now,
            };
            _context.Categorias.Add(categoria);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { Message = "Categoria criada com sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateCategoria(int id, CategoriaDto categoriaDto)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null)
            {
                return NotFound();
            }
            categoria.Nome = categoriaDto.Nome;
            await _context.SaveChangesAsync();
            return StatusCode(200, new { Message = "Categoria atualizada com sucesso!" });
        }
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteCategoria(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null)
            {
                return NotFound();
            }
            categoria.DeletedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return StatusCode(200, new { Message = "Categoria deletada com sucesso!" });
        }
    }
}
