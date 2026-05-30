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
public class HoleritesController(AppDbContext context) : ControllerBase
{
    private static decimal CalcularSalarioLiquido(decimal salarioBase, CreateHoleriteDto holerite)
    {
        var salarioLiquido = salarioBase
                             + holerite.HorasExtra * (salarioBase / 160m)
                             + salarioBase * (holerite.Beneficios / 100m)
                             - salarioBase * (holerite.Outros / 100m)
                             - salarioBase * (holerite.INSS / 100m)
                             - salarioBase * (holerite.IRRF / 100m);
        return salarioLiquido;
    }

    [HttpGet]
    public async Task<ActionResult<List<HoleriteDto>>> GetAll([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);
        var holerites = context.Holerites
            .AsNoTracking()
            .Select(h => new HoleriteDto
            {
                Id = h.Id,
                NomeFuncionario = h.Funcionario.Nome,
                MesReferencia = h.Referencia,
                SalarioBase = h.SalarioBase,
                SalarioLiquido = h.SalarioLiquido,
                Status = h.Status,
                CreatedAt = h.CreatedAt
            });
        var response = await holerites.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return StatusCode(200, new { response });
    }
    [HttpGet("/api/Holerites/dashboard")]
    public async Task<ActionResult> GetDashboard([FromQuery] int year, [FromQuery] int month)
    {
        var dados = await context.Holerites
            .AsNoTracking()
            .Select(h => new
            {
                IsPaga = h.Status == Status.Pago,
                IsPendente = h.Status == Status.Pendente,
                Valor = h.SalarioLiquido
            })
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalPagos = g.Count(x => x.IsPaga),
                Total = g.Sum(h => h.Valor),
                TotalPendentes = g.Count(x => x.IsPendente)
            })
            .FirstOrDefaultAsync();
        return Ok(new { data = dados });
    }
    [HttpGet("/api/Holerites/mensal")]
    public async Task<ActionResult> GetMensal([FromQuery] int year, int month)
    {
        if (month < 1 || month > 12 || year < 1)
        {
            return BadRequest("Ano ou mês informados são inválidos.");
        }
        DateTime dateInicio = new DateTime(year, month, 1);
        DateTime dateFim = dateInicio.AddMonths(1);

        var totalSalarios = await context.Holerites
            .AsNoTracking()
            .Where(h => h.CreatedAt >= dateInicio && h.CreatedAt < dateFim)
            .SumAsync(h => h.SalarioLiquido);
        return Ok(new { totalSalarios });
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<HoleriteDto>> GetById(int id)
    {
        var holerite = await context.Holerites
            .Include(h => h.Funcionario)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (holerite == null) return NotFound(new { message = "Holerite Não Encontrado" });
        var holeriteDto = new HoleriteDto
        {
            Id = holerite.Id,
            NomeFuncionario = holerite.Funcionario.Nome,
            MesReferencia = holerite.Referencia,
            HorasExtra = holerite.HoraExtra,
            SalarioBase = holerite.SalarioBase,
            INSS = holerite.INSS,
            IRRF = holerite.IRRF,
            FuncionarioId = holerite.FuncionarioId,
            Beneficios = holerite.Beneficios,
            Outros = holerite.Outros,
            SalarioLiquido = holerite.SalarioLiquido,
            Status = holerite.Status,
            CreatedAt = holerite.CreatedAt
        };
        return StatusCode(200, new { holeriteDto });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateHoleriteDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var funcionario = await context.Funcionarios
                .FromSqlInterpolated($"SELECT * FROM Funcionarios WITH (UPDLOCK) WHERE Id = {dto.FuncionarioId}")
                .FirstOrDefaultAsync();

            if (funcionario == null) return NotFound(new { message = "Funcionário não encontrado!" });
            var salarioLiquido = CalcularSalarioLiquido(funcionario.Salario, dto);

            var newHolerite = new Holerite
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
                CreatedAt = DateTime.Now
            };

            context.Holerites.Add(newHolerite);

            await context.SaveChangesAsync();

            var newPagamento = new Pagamento
            {
                HoleriteId = newHolerite.Id,
                DataPagamento = dto.DataPagamento,
                DataVencimento = dto.DataVencimento,
                Descricao = $"Pagamento de Salário Refente a: {dto.MesReferencia:MM/yyyy} - {funcionario.Nome}",
                Valor = salarioLiquido,
                Status = Status.Pendente
            };

            context.Pagamentos.Add(newPagamento);
            await context.SaveChangesAsync();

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
    public async Task<IActionResult> Update(int id, [FromBody] CreateHoleriteDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            // 1. Lock no Holerite que está sendo editado
            var holeriteToUpdate = await context.Holerites
                .FromSqlInterpolated($"SELECT * FROM Holerites WITH (UPDLOCK) WHERE Id = {id}")
                .FirstOrDefaultAsync();

            if (holeriteToUpdate == null) return NotFound();

            // 2. Busca o Pagamento vinculado e verifica o status
            var pagamento = await context.Pagamentos
                .FirstOrDefaultAsync(p => p.HoleriteId == holeriteToUpdate.Id);

            if (pagamento != null && pagamento.Status == Status.Pago)
                return BadRequest(new { message = "Não é possível alterar um holerite que já foi PAGO." });

            var funcionario = await context.Funcionarios
                .FromSqlInterpolated($"SELECT * FROM Funcionarios WITH (UPDLOCK) WHERE Id = {dto.FuncionarioId}")
                .FirstOrDefaultAsync();

            if (funcionario == null) return NotFound(new { message = "Funcionário não encontrado!" });

            var novoSalarioLiquido = CalcularSalarioLiquido(funcionario.Salario, dto);

            holeriteToUpdate.FuncionarioId = dto.FuncionarioId;
            holeriteToUpdate.Referencia = dto.MesReferencia;
            holeriteToUpdate.HoraExtra = dto.HorasExtra;
            holeriteToUpdate.SalarioBase = funcionario.Salario;
            holeriteToUpdate.INSS = dto.INSS;
            holeriteToUpdate.IRRF = dto.IRRF;
            holeriteToUpdate.Status = dto.Status;
            holeriteToUpdate.Beneficios = dto.Beneficios;
            holeriteToUpdate.Outros = dto.Outros;
            holeriteToUpdate.SalarioLiquido = novoSalarioLiquido;

            context.Holerites.Update(holeriteToUpdate);

            if (pagamento != null)
            {
                pagamento.DataPagamento = dto.DataPagamento;
                pagamento.DataVencimento = dto.DataVencimento;
                pagamento.Descricao =
                    $"Pagamento holerite {dto.MesReferencia:MM/yyyy} - {funcionario.Nome} (ATUALIZADO)";
                pagamento.Valor = novoSalarioLiquido;

                context.Pagamentos.Update(pagamento);
            }

            await context.SaveChangesAsync();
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
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var holerite = await context.Holerites.FindAsync(id);
            if (holerite == null) return NotFound();

            var agora = DateTime.UtcNow;
            holerite.DeletedAt = agora;

            var pagamento = await context.Pagamentos
                .FirstOrDefaultAsync(p => p.HoleriteId == id && p.Status == Status.Pendente);

            if (pagamento != null) pagamento.DeletedAt = agora;
            await context.SaveChangesAsync();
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