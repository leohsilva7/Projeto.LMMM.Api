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
public class ParceirosController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ParceiroDto>>> GetParceiros([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var parceiros = context.Parceiros
            .AsNoTracking()
            .Select(p => new ParceiroDto
            {
                Id = p.Id,
                Nome = p.Nome,
                Telefone = p.Telefone,
                Email = p.Email,
                Estado = p.Estado,
                Cep = p.Cep,
                Fornecedor = p.Fornecedor,
                Ativo = p.Ativo
            });
        var response = await parceiros.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/api/Parceiros/opcoes")]
    public async Task<IActionResult> GetOpcoes(
        [FromQuery] string? query,
        [FromQuery] bool? fornecedor)
    {
        var queryable = context.Parceiros.AsNoTracking();

        if (fornecedor.HasValue) queryable = queryable.Where(p => p.Fornecedor == fornecedor.Value);

        if (!string.IsNullOrWhiteSpace(query))
            queryable = queryable.Where(p => EF.Functions.Like(p.Nome, $"%{query}%"));

        var parceiros = await queryable
            .OrderBy(p => p.Nome)
            .Take(25)
            .Select(p => new { p.Id, p.Nome })
            .ToListAsync();

        return Ok(new { parceiros });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ParceiroDto>> GetParceiroById(int id)
    {
        var parceiro = await context.Parceiros.FindAsync(id);
        if (parceiro == null) return NotFound();
        var parceiroDto = new ParceiroDto
        {
            Id = parceiro.Id,
            Nome = parceiro.Nome,
            Email = parceiro.Email,
            Documento = parceiro.Documento,
            Telefone = parceiro.Telefone,
            Cep = parceiro.Cep,
            Numero = parceiro.Numero,
            Complemento = parceiro.Complemento,
            Rua = parceiro.Rua,
            Bairro = parceiro.Bairro,
            Estado = parceiro.Estado,
            Fornecedor = parceiro.Fornecedor,
            Ativo = parceiro.Ativo,
            CreatedAt = parceiro.CreatedAt
        };
        return StatusCode(200, new { data = parceiroDto });
    }

    [HttpPost]
    public async Task<IActionResult> CreateParceiro([FromBody] ParceiroDto dto)
    {
        if (await context.Parceiros
                .AnyAsync(p => p.Email == dto.Email || p.Documento == dto.Documento || p.Telefone == dto.Telefone))
            return StatusCode(400, new { message = "Esse Parceiro Já Existe" });
        var newParceiro = new Parceiro
        {
            Nome = dto.Nome,
            Email = dto.Email,
            Documento = dto.Documento,
            Telefone = dto.Telefone,
            Cep = dto.Cep,
            Numero = dto.Numero,
            Complemento = dto.Complemento,
            Rua = dto.Rua,
            Bairro = dto.Bairro,
            Estado = dto.Estado,
            Fornecedor = dto.Fornecedor,
            Ativo = dto.Ativo,
            CreatedAt = DateTime.Now
        };
        context.Parceiros.Add(newParceiro);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Parceiro Criado com Sucesso!" });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateParceiro(int id, [FromBody] ParceiroDto dto)
    {
        var parceiro = await context.Parceiros.FindAsync(id);
        if (parceiro == null) return NotFound();
        if (!parceiro.Ativo)
            return StatusCode(400, new { message = "Você Não Pode Atualizar um Parceiro que Não Está Ativo" });
        parceiro.Nome = dto.Nome;
        parceiro.Email = dto.Email;
        parceiro.Documento = dto.Documento;
        parceiro.Telefone = dto.Telefone;
        parceiro.Cep = dto.Cep;
        parceiro.Numero = dto.Numero;
        parceiro.Complemento = dto.Complemento;
        parceiro.Rua = dto.Rua;
        parceiro.Bairro = dto.Bairro;
        parceiro.Estado = dto.Estado;
        parceiro.Fornecedor = dto.Fornecedor;
        parceiro.Ativo = dto.Ativo;

        context.Parceiros.Update(parceiro);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Parceiro Atualizado com Sucesso!" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteParceiro(int id)
    {
        var parceiro = await context.Parceiros.FindAsync(id);
        if (parceiro == null) return NotFound();
        parceiro.Ativo = false;
        parceiro.DeletedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Parceiro Deletado com Sucesso!" });
    }
}