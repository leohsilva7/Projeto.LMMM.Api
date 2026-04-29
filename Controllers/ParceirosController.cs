using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;

namespace Projeto.LMMM.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ParceirosController : ControllerBase
    {
        private readonly AppDbContext _context;
        public ParceirosController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<ParceiroDto>>> GetParceiros()
        {
            List<ParceiroDto>? parceiros = await _context.Parceiros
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
                    Tipo = p.Tipo,
                }).ToListAsync();
            return StatusCode(200, new { parceiros });
        }
        [HttpPost]
        public async Task<IActionResult> CreateParceiro([FromBody] ParceiroDto dto)
        {
            Parceiro? existingParceiro = await _context.Parceiros
                .FirstOrDefaultAsync(p => p.Email == dto.Email || p.Documento == dto.Documento);
            if (existingParceiro != null)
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
                Tipo = dto.Tipo,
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
            parceiro.Tipo = dto.Tipo;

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
            _context.Parceiros.Remove(parceiro);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Parceiro Deletado com Sucesso!" });
        }
    }
}
