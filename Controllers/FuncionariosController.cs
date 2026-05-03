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
    public class FuncionariosController : ControllerBase
    {
        private readonly AppDbContext _context;
        public FuncionariosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<FuncionarioDto>>> GetAll([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<FuncionarioDto>? funcionarios = _context.Funcionarios.Select(f => new FuncionarioDto
            {
                Nome = f.Nome,
                Salario = f.Salario,
                DataNascimento = f.DataNascimento,
                DataContrato = f.DataContrato,
                Cargo = f.Cargo,
                Telefone = f.Telefone,
                Cep = f.Cep,
                Numero = f.Numero,
                Complemento = f.Complemento,
                Rua = f.Rua,
                Bairro = f.Bairro,
                Estado = f.Estado
            });
            PagedResponse<FuncionarioDto> response = await funcionarios.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpPost]
        public async Task<IActionResult> CreateFuncionario([FromBody] FuncionarioDto dto)
        {
            if (await _context.Funcionarios.AnyAsync(f => f.Nome == dto.Nome && f.DataNascimento == dto.DataNascimento))
            {
                return StatusCode(400, new { message = "Funcionário já existe!" });
            }
            Funcionario newFuncionario = new Funcionario
            {
                Nome = dto.Nome,
                Salario = dto.Salario,
                DataNascimento = dto.DataNascimento,
                Cargo = dto.Cargo,
                Telefone = dto.Telefone,
                DataContrato = dto.DataContrato,
                Cep = dto.Cep,
                Numero = dto.Numero,
                Complemento = dto.Complemento,
                Rua = dto.Rua,
                Bairro = dto.Bairro,
                Estado = dto.Estado
            };
            _context.Funcionarios.Add(newFuncionario);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Funcionário criado com sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateFuncionario(int id, [FromBody] FuncionarioDto dto)
        {
            Funcionario? funcionario = await _context.Funcionarios.FindAsync(id);
            if (funcionario == null)
            {
                return NotFound();
            }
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

            _context.Funcionarios.Update(funcionario);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Funcionário atualizado com sucesso!" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFuncionario([FromRoute] int id)
        {
            Funcionario? funcionario = await _context.Funcionarios.FindAsync(id);
            if (funcionario == null)
            {
                return NotFound();
            }
            _context.Funcionarios.Remove(funcionario);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Funcionário deletado com sucesso!" });
        }
    }
}
