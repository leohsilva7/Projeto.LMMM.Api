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
public class FuncionariosController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FuncionarioDto>>> GetAll([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var funcionarios = context.Funcionarios
            .AsNoTracking()
            .Select(f => new FuncionarioDto
            {
                Id = f.Id,
                Nome = f.Nome,
                Salario = f.Salario,
                DataContrato = f.DataContrato,
                Cargo = f.Cargo,
                Telefone = f.Telefone,
                Ativo = f.Ativo,
                CreatedAt = f.CreatedAt
            });
        var response = await funcionarios.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }

    [HttpGet("/api/Funcionarios/dashboard")]
    public async Task<ActionResult> GetDashboard()
    {
        var totalAtivos = await context.Funcionarios
            .AsNoTracking()
            .CountAsync(f => f.Ativo);
        return Ok(new { totalAtivos });
    }

    [HttpGet("/api/Funcionarios/opcoes")]
    public async Task<IActionResult> GetOpcoes([FromQuery] string? query)
    {
        var queryable = context.Funcionarios.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
            queryable = queryable.Where(f => EF.Functions.Like(f.Nome, $"%{query}%"));
        var funcionarios = await queryable
            .OrderBy(f => f.Nome)
            .Take(25)
            .Select(f => new { f.Id, f.Nome })
            .ToListAsync();

        return Ok(new { funcionarios });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<FuncionarioDto>> GetById(int id)
    {
        var funcionario = await context.Funcionarios.FindAsync(id);
        if (funcionario == null) return NotFound();
        var funcionarioDto = new FuncionarioDto
        {
            Nome = funcionario.Nome,
            Salario = funcionario.Salario,
            DataNascimento = funcionario.DataNascimento,
            DataContrato = funcionario.DataContrato,
            Cargo = funcionario.Cargo,
            Cpf = funcionario.Cpf,
            Email = funcionario.Email,
            Telefone = funcionario.Telefone,
            Cep = funcionario.Cep,
            Numero = funcionario.Numero,
            Complemento = funcionario.Complemento,
            Rua = funcionario.Rua,
            Bairro = funcionario.Bairro,
            Estado = funcionario.Estado,
            Ativo = funcionario.Ativo,
            CreatedAt = funcionario.CreatedAt
        };
        return StatusCode(200, new { funcionarioDto });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FuncionarioDto dto)
    {
        if (await context.Funcionarios.AnyAsync(f => f.Cpf == dto.Cpf))
            return StatusCode(400, new { message = "Funcionário já existe!" });
        var newFuncionario = new Funcionario
        {
            Nome = dto.Nome,
            Salario = dto.Salario,
            DataNascimento = dto.DataNascimento,
            Cargo = dto.Cargo,
            Cpf = dto.Cpf,
            Email = dto.Email,
            Telefone = dto.Telefone,
            DataContrato = dto.DataContrato,
            Cep = dto.Cep,
            Numero = dto.Numero,
            Complemento = dto.Complemento,
            Rua = dto.Rua,
            Bairro = dto.Bairro,
            Estado = dto.Estado,
            CreatedAt = DateTime.Now
        };
        context.Funcionarios.Add(newFuncionario);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Funcionário criado com sucesso!" });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] FuncionarioDto dto)
    {
        var funcionario = await context.Funcionarios.FindAsync(id);
        if (funcionario == null) return NotFound();
        if (!funcionario.Ativo)
            return StatusCode(400, new { message = "Você não Pode Atualizar um Funcionário Desativado." });
        funcionario.Nome = dto.Nome;
        funcionario.Salario = dto.Salario;
        funcionario.DataNascimento = dto.DataNascimento;
        funcionario.DataContrato = dto.DataContrato;
        funcionario.Cargo = dto.Cargo;
        funcionario.Telefone = dto.Telefone;
        funcionario.Cep = dto.Cep;
        funcionario.Numero = dto.Numero;
        funcionario.Complemento = dto.Complemento;
        funcionario.Rua = dto.Rua;
        funcionario.Bairro = dto.Bairro;
        funcionario.Estado = dto.Estado;

        context.Funcionarios.Update(funcionario);
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Funcionário atualizado com sucesso!" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var funcionario = await context.Funcionarios.FindAsync(id);
        if (funcionario == null) return NotFound();
        funcionario.DeletedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return StatusCode(200, new { message = "Funcionário deletado com sucesso!" });
    }
}