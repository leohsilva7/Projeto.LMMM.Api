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
        private decimal CalcularSalarioLiquido(decimal salarioBase, CreateHoleriteDto holerite)
        {
            decimal salarioLiquido = salarioBase
                + (holerite.HorasExtra * (salarioBase / 160))
                + (salarioBase * (holerite.Beneficios / 100))
                - (salarioBase * (holerite.Outros / 100))
                - (salarioBase * (holerite.INSS / 100))
                - (salarioBase * (holerite.IRRF / 100));
            return salarioLiquido;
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
                    SalarioLiquido = h.SalarioLiquido,
                    CreatedAt = h.CreatedAt,
                });
            PagedResponse<HoleriteDto> response = await holerites.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<HoleriteDto>> GetHoleriteById(int id)
        {
            Holerite? holerite = await _context.Holerites
                .Include(h => h.Funcionario)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (holerite == null)
            {
                return NotFound(new { message = "Holerite Não Encontrado" });
            }
            HoleriteDto holeriteDto = new HoleriteDto
            {
                NomeFuncionario = holerite.Funcionario.Nome,
                MesReferencia = holerite.Referencia,
                HorasExtra = holerite.HoraExtra,
                SalarioBase = holerite.SalarioBase,
                INSS = holerite.INSS,
                IRRF = holerite.IRRF,
                Beneficios = holerite.Beneficios,
                Outros = holerite.Outros,
                SalarioLiquido = holerite.SalarioLiquido,
                CreatedAt = holerite.CreatedAt,
            };
            return StatusCode(200, new { holeriteDto });
        }
        [HttpPost]
        public async Task<IActionResult> CreateHolerite([FromBody] CreateHoleriteDto dto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var funcionario = await _context.Funcionarios
                    .FromSqlInterpolated($"SELECT * FROM Funcionarios WITH (UPDLOCK) WHERE Id = {dto.FuncionarioId}")
                    .FirstOrDefaultAsync();

                if (funcionario == null) return NotFound(new { message = "Funcionário não encontrado!" });
                decimal salarioLiquido = CalcularSalarioLiquido(funcionario.Salario, dto);

                Holerite newHolerite = new Holerite
                {
                    FuncionarioId = dto.FuncionarioId,
                    Referencia = dto.MesReferencia,
                    HoraExtra = dto.HorasExtra,
                    SalarioBase = funcionario.Salario,
                    INSS = dto.INSS,
                    IRRF = dto.IRRF,
                    Beneficios = dto.Beneficios,
                    Outros = dto.Outros,
                    SalarioLiquido = salarioLiquido,
                    CreatedAt = DateTime.Now,
                };

                _context.Holerites.Add(newHolerite);

                await _context.SaveChangesAsync();

                Pagamento newPagamento = new Pagamento
                {
                    HoleriteId = newHolerite.Id,
                    DataPagamento = dto.DataPagamento,
                    DataVencimento = dto.DataVencimento,
                    Descricao = $"Pagamento de Salário Refente a: {dto.MesReferencia:MM/yyyy} - {funcionario.Nome}",
                    Valor = salarioLiquido,
                    Status = Status.Pendente,
                };

                _context.Pagamentos.Add(newPagamento);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return StatusCode(201, new { message = "Holerite e Título Financeiro criados!" });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Erro interno ao gerar folha.");
            }
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateHolerite(int id, [FromBody] CreateHoleriteDto dto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Lock no Holerite que está sendo editado
                var holeriteToUpdate = await _context.Holerites
                    .FromSqlInterpolated($"SELECT * FROM Holerites WITH (UPDLOCK) WHERE Id = {id}")
                    .FirstOrDefaultAsync();

                if (holeriteToUpdate == null) return NotFound();

                // 2. Busca o Pagamento vinculado e verifica o status
                var pagamento = await _context.Pagamentos
                    .FirstOrDefaultAsync(p => p.HoleriteId == holeriteToUpdate.Id);

                if (pagamento != null && pagamento.Status == Status.Pago)
                {
                    return BadRequest(new { message = "Não é possível alterar um holerite que já foi PAGO." });
                }

                var funcionario = await _context.Funcionarios
                    .FromSqlInterpolated($"SELECT * FROM Funcionarios WITH (UPDLOCK) WHERE Id = {dto.FuncionarioId}")
                    .FirstOrDefaultAsync();

                if (funcionario == null) return NotFound(new { message = "Funcionário não encontrado!" });

                decimal novoSalarioLiquido = CalcularSalarioLiquido(funcionario.Salario, dto);

                holeriteToUpdate.FuncionarioId = dto.FuncionarioId;
                holeriteToUpdate.Referencia = dto.MesReferencia;
                holeriteToUpdate.HoraExtra = dto.HorasExtra;
                holeriteToUpdate.SalarioBase = funcionario.Salario;
                holeriteToUpdate.INSS = dto.INSS;
                holeriteToUpdate.IRRF = dto.IRRF;
                holeriteToUpdate.Beneficios = dto.Beneficios;
                holeriteToUpdate.Outros = dto.Outros;
                holeriteToUpdate.SalarioLiquido = novoSalarioLiquido;

                _context.Holerites.Update(holeriteToUpdate);

                if (pagamento != null)
                {
                    pagamento.DataPagamento = dto.DataPagamento;
                    pagamento.DataVencimento = dto.DataVencimento;
                    pagamento.Descricao = $"Pagamento holerite {dto.MesReferencia:MM/yyyy} - {funcionario.Nome} (ATUALIZADO)";
                    pagamento.Valor = novoSalarioLiquido;

                    _context.Pagamentos.Update(pagamento);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Holerite e Título Financeiro atualizados com sucesso!" });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Erro ao atualizar o holerite.");
            }
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHolerite(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var holerite = await _context.Holerites.FindAsync(id);
                if (holerite == null) return NotFound();

                var agora = DateTime.UtcNow;
                holerite.DeletedAt = agora;

                var pagamento = await _context.Pagamentos
                    .FirstOrDefaultAsync(p => p.HoleriteId == id && p.Status == Status.Pendente);

                if (pagamento != null)
                {
                    pagamento.DeletedAt = agora;
                }
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Holerite e Pagamento removidos." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}