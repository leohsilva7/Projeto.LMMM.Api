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
    public class HoleritesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public HoleritesController(AppDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<ActionResult<List<HoleriteDto>>> GetHolerites([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
            IQueryable<HoleriteDto>? holerites = _context.Holerites
                .Include(h => h.Funcionario)
                .Select(h => new HoleriteDto
                {
                    NomeFuncionario = h.Funcionario.Nome,
                    MesReferencia = h.Referencia,
                    HorasExtra = h.HoraExtra,
                    SalarioBase = h.SalarioBase,
                    INSS = h.INSS,
                    IRRF = h.IRRF,
                    Beneficios = h.Beneficios,
                    Outros = h.Outros,
                    SalarioLiquido = h.SalarioLiquido
                });
            PagedResponse<HoleriteDto> response = await holerites.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpPost]
        public async Task<IActionResult> CreateHolerite([FromBody] CreateHoleriteDto holerite)
        {
            if (await _context.Holerites.AnyAsync(h => h.FuncionarioId == holerite.FuncionarioId && h.Referencia == holerite.MesReferencia))
            {
                return BadRequest(new { message = "Holerite para este funcionário e mês de referência já existe!" });
            }
            Funcionario? funcionario = await _context.Funcionarios.FindAsync(holerite.FuncionarioId);
            if (funcionario == null)
            {
                return NotFound(new { message = "Funcionário não encontrado!" });
            }

            decimal salarioLiquido = funcionario.Salario
                + (holerite.HorasExtra * (funcionario.Salario / 160))
                + (funcionario.Salario * (holerite.Beneficios / 100))
                - (funcionario.Salario * (holerite.Outros / 100))
                - (funcionario.Salario * (holerite.INSS / 100))
                - (funcionario.Salario * (holerite.IRRF / 100));

            Holerite newHolerite = new Holerite
            {
                FuncionarioId = holerite.FuncionarioId,
                Referencia = holerite.MesReferencia,
                HoraExtra = holerite.HorasExtra,
                SalarioBase = funcionario.Salario,
                INSS = holerite.INSS,
                IRRF = holerite.IRRF,
                Beneficios = holerite.Beneficios,
                Outros = holerite.Outros,
                SalarioLiquido = salarioLiquido,
            };

            _context.Holerites.Add(newHolerite);
            await _context.SaveChangesAsync();

            Pagamento newPagamento = new Pagamento
            {
                HoleriteId = newHolerite.Id,
                DataPagamento = holerite.DataPagamento,
                DataVencimento = holerite.DataVencimento,
                Descricao = $"Pagamento referente ao holerite do mês {holerite.MesReferencia:MM/yyyy} para o funcionário {funcionario.Nome}",
                Valor = salarioLiquido,
                Status = Status.Pendente,
            };
            _context.Pagamentos.Add(newPagamento);
            await _context.SaveChangesAsync();

            return StatusCode(201, new { message = "Holerite criado com sucesso!" });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateHolerite(int id, [FromBody] CreateHoleriteDto dto)
        {
            Holerite? holeriteToUpdate = await _context.Holerites.FindAsync(id);
            if (holeriteToUpdate == null) return NotFound();

            Funcionario? funcionario = await _context.Funcionarios.FindAsync(dto.FuncionarioId);
            if (funcionario == null) return NotFound(new { message = "Funcionário não encontrado!" });

            var pagamento = await _context.Pagamentos.FirstOrDefaultAsync(p => p.HoleriteId == holeriteToUpdate.Id);

            decimal salarioLiquido = funcionario.Salario
                + (dto.HorasExtra * (funcionario.Salario / 160))
                + (funcionario.Salario * (dto.Beneficios / 100))
                - (funcionario.Salario * (dto.Outros / 100))
                - (funcionario.Salario * (dto.INSS / 100))
                - (funcionario.Salario * (dto.IRRF / 100));

            holeriteToUpdate.FuncionarioId = dto.FuncionarioId;
            holeriteToUpdate.Referencia = dto.MesReferencia;
            holeriteToUpdate.HoraExtra = dto.HorasExtra;
            holeriteToUpdate.SalarioBase = funcionario.Salario;
            holeriteToUpdate.INSS = dto.INSS;
            holeriteToUpdate.IRRF = dto.IRRF;
            holeriteToUpdate.Beneficios = dto.Beneficios;
            holeriteToUpdate.Outros = dto.Outros;
            holeriteToUpdate.SalarioLiquido = salarioLiquido;

            _context.Holerites.Update(holeriteToUpdate);

            if (pagamento != null)
            {
                pagamento.HoleriteId = holeriteToUpdate.Id;
                pagamento.DataPagamento = dto.DataPagamento;
                pagamento.DataVencimento = dto.DataVencimento;
                pagamento.Descricao = $"Pagamento referente ao holerite do mês {dto.MesReferencia:MM/yyyy} para o funcionário {funcionario.Nome}";
                pagamento.Valor = salarioLiquido;
                pagamento.Status = Status.Pendente;

                _context.Pagamentos.Update(pagamento);
            }
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Holerite atualizado com sucesso!" });
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHolerite(int id)
        {
            Holerite? holerite = await _context.Holerites.FindAsync(id);
            if (holerite == null) return NotFound();
            Pagamento? pagamento = await _context.Pagamentos.FirstOrDefaultAsync(p => p.HoleriteId == holerite.Id);
            if (pagamento != null)
            {
                _context.Pagamentos.Remove(pagamento);
                await _context.SaveChangesAsync();
            }
            _context.Holerites.Remove(holerite);
            await _context.SaveChangesAsync();
            return StatusCode(200, new { message = "Holerite deletado com sucesso!" });
        }
    }
}
