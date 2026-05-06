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
    public class ParceirosController : ControllerBase
    {
        private readonly AppDbContext _context;
        public ParceirosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<ParceiroDto>>> GetParceiros([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<ParceiroDto>? parceiros = _context.Parceiros
                .Select(p => new ParceiroDto
                {
                    Nome = p.Nome,
                    Email = p.Email,
                    Documento = p.Documento,
                    Telefone = p.Telefone,
                    Cep = p.Cep,
                    Numero = p.Numero,
                    Complemento = p.Complemento,
                    Rua = p.Rua,
                    Bairro = p.Bairro,
                    Estado = p.Estado,
                    Fornecedor = p.Fornecedor,
                    Ativo = p.Ativo,
                    CreatedAt = p.CreatedAt,
                });
            PagedResponse<ParceiroDto> response = await parceiros.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<ParceiroDto>> GetParceiroById(int id)
        {
            Parceiro? parceiro = await _context.Parceiros.FindAsync(id);
            if (parceiro == null)
            {
                return NotFound();
            }
            ParceiroDto parceiroDto = new ParceiroDto
            {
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
                CreatedAt = parceiro.CreatedAt,
            };
            return StatusCode(200, new { parceiroDto });
        }
        [HttpPost]
        public async Task<IActionResult> CreateParceiro([FromBody] ParceiroDto dto)
        {
            if (await _context.Parceiros.AnyAsync(p => p.Email == dto.Email && p.Documento == dto.Documento))
            {
                return StatusCode(400, new { message = "Esse Parceiro Já Existe" });
            }
            Parceiro newParceiro = new Parceiro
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
                CreatedAt = DateTime.Now,
            };
            _context.Parceiros.Add(newParceiro);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Parceiro Criado com Sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateParceiro(int id, [FromBody] ParceiroDto dto)
        {
            Parceiro? parceiro = await _context.Parceiros.FindAsync(id);
            if (parceiro == null)
            {
                return NotFound();
            }
            if (!parceiro.Ativo)
            {
                return StatusCode(400, new { message = "Você Não Pode Atualizar um Parceiro que Não Está Ativo" });
            }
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

            _context.Parceiros.Update(parceiro);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Parceiro Atualizado com Sucesso!" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteParceiro(int id)
        {
            Parceiro? parceiro = await _context.Parceiros.FindAsync(id);
            if (parceiro == null)
            {
                return NotFound();
            }
            parceiro.DeletedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Parceiro Deletado com Sucesso!" });
        }
    }
}