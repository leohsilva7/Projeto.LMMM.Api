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
public class EstoquesController(AppDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<EntradaDto>>> GetEntradas([FromQuery] PaginationFilter filter)
    {
        var validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

        var entradas = context.Entradas
            .AsNoTracking()
            .Select(e => new EntradaDto
            {
                Id = e.Id,
                NomeProduto = e.Produto.Nome,
                Qtd = e.Qtd,
                Saida = e.Saida,
                DataHora = e.DataHora
            });

        var response = await entradas.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
        return Ok(new { response });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EntradaDto>> GetEntradaById(int id)
    {
        var entrada = await context.Entradas
            .AsNoTracking()
            .Include(e => e.Produto)
            .ThenInclude(p => p.Fornecedor)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (entrada == null)
            return NotFound(new { message = "Movimentação de Estoque Não Encontrada" });

        var entradaResponse = new EntradaDto
        {
            Id = entrada.Id,
            NomeProduto = entrada.Produto.Nome,
            NomeFornecedor = entrada.Produto.Fornecedor?.Nome ?? "Sem Fornecedor",
            DataHora = entrada.DataHora,
            Qtd = entrada.Qtd,
            Valor = entrada.Valor,
            Saida = entrada.Saida,
            Motivo = entrada.Motivo,
            CreatedAt = entrada.CreatedAt
        };

        return Ok(entradaResponse);
    }

    [HttpPost]
    public async Task<IActionResult> CreateEntrada(CriarEntradaDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var produto = await context.Produtos
                .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {dto.ProdutoId}")
                .FirstOrDefaultAsync();

            if (produto == null)
                return NotFound(new { message = "Produto não encontrado" });

            if (dto.Saida && dto.Qtd > produto.QtdEstoque)
                return BadRequest(new
                    { errors = new { Qtd = $"Estoque Insuficiente. Estoque Atual: {produto.QtdEstoque}" } });

            var entrada = new Entrada
            {
                ProdutoId = dto.ProdutoId,
                DataHora = dto.DataHora,
                Qtd = dto.Qtd,
                Valor = produto.Valor * dto.Qtd,
                Saida = dto.Saida,
                Motivo = dto.Motivo,
                CreatedAt = DateTime.UtcNow
            };

            produto.QtdEstoque += dto.Saida ? -dto.Qtd : dto.Qtd;

            context.Produtos.Update(produto);
            context.Entradas.Add(entrada);

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            var responseMessage = produto.QtdEstoque <= produto.EstoqueMin
                ? "Movimentação Adicionada com Sucesso. ATENÇÃO: O ESTOQUE ATINGIU OU ESTÁ ABAIXO DO LIMITE MÍNIMO"
                : "Movimentação Adicionada com Sucesso!";

            return StatusCode(201, new { message = responseMessage });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEntrada(int id, CriarEntradaDto dto)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var entradaParaAtualizar = await context.Entradas.FirstOrDefaultAsync(e => e.Id == id);
            if (entradaParaAtualizar == null)
                return NotFound(new { message = "Movimentação não encontrada" });

            List<Produto> produtos;

            if (entradaParaAtualizar.ProdutoId == dto.ProdutoId)
            {
                var prod = await context.Produtos
                    .FromSqlInterpolated(
                        $"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {entradaParaAtualizar.ProdutoId}")
                    .FirstOrDefaultAsync();

                if (prod == null) return NotFound(new { message = "Produto não encontrado" });
                produtos = [prod];
            }
            else
            {
                var idMin = Math.Min(entradaParaAtualizar.ProdutoId, dto.ProdutoId);
                var idMax = Math.Max(entradaParaAtualizar.ProdutoId, dto.ProdutoId);

                produtos = await context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {idMin} OR Id = {idMax}")
                    .ToListAsync();

                if (produtos.Count < 2)
                    return BadRequest(new { message = "Um ou ambos os produtos não foram encontrados." });
            }

            var produtoAntigo = produtos.First(p => p.Id == entradaParaAtualizar.ProdutoId);
            var produtoNovo = produtos.First(p => p.Id == dto.ProdutoId);

            var estoqueSimuladoAntigo = produtoAntigo.QtdEstoque +
                                        (entradaParaAtualizar.Saida
                                            ? entradaParaAtualizar.Qtd
                                            : -entradaParaAtualizar.Qtd);

            if (estoqueSimuladoAntigo < 0)
                return BadRequest(new
                {
                    errors = new
                    {
                        Qtd =
                            $"Operação cancelada. Desfazer a movimentação antiga deixaria o produto antigo com estoque negativo ({estoqueSimuladoAntigo})."
                    }
                });

            if (entradaParaAtualizar.ProdutoId == dto.ProdutoId)
            {
                var estoqueFinal = estoqueSimuladoAntigo + (dto.Saida ? -dto.Qtd : dto.Qtd);
                if (estoqueFinal < 0)
                    return BadRequest(new
                    {
                        errors = new
                            { Qtd = $"Estoque Insuficiente após a alteração. Estoque resultante seria: {estoqueFinal}" }
                    });

                produtoAntigo.QtdEstoque = estoqueFinal;
            }
            else
            {
                var estoqueFinalNovo = produtoNovo.QtdEstoque + (dto.Saida ? -dto.Qtd : dto.Qtd);
                if (estoqueFinalNovo < 0)
                    return BadRequest(new
                    {
                        errors = new
                        {
                            Qtd =
                                $"Estoque Insuficiente no novo produto ({produtoNovo.Nome}). Estoque Atual: {produtoNovo.QtdEstoque}"
                        }
                    });

                produtoAntigo.QtdEstoque = estoqueSimuladoAntigo;
                produtoNovo.QtdEstoque = estoqueFinalNovo;
                context.Produtos.Update(produtoNovo);
            }

            context.Produtos.Update(produtoAntigo);

            entradaParaAtualizar.ProdutoId = dto.ProdutoId;
            entradaParaAtualizar.DataHora = dto.DataHora;
            entradaParaAtualizar.Qtd = dto.Qtd;
            entradaParaAtualizar.Valor = produtoNovo.Valor * dto.Qtd;
            entradaParaAtualizar.Saida = dto.Saida;
            entradaParaAtualizar.Motivo = dto.Motivo;

            context.Entradas.Update(entradaParaAtualizar);

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            var produtoAlerta = entradaParaAtualizar.ProdutoId == dto.ProdutoId ? produtoAntigo : produtoNovo;
            var responseMessage = produtoAlerta.QtdEstoque <= produtoAlerta.EstoqueMin
                ? "Movimentação Atualizada com Sucesso. ATENÇÃO: O ESTOQUE ATINGIU OU ESTÁ ABAIXO DO LIMITE MÍNIMO"
                : "Movimentação Atualizada com Sucesso!";

            return Ok(new { message = responseMessage });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEntrada(int id)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var entrada = await context.Entradas
                .FromSqlInterpolated($"SELECT * FROM Entradas WITH (UPDLOCK) WHERE Id = {id}")
                .FirstOrDefaultAsync();

            if (entrada == null)
                return NotFound(new { message = "Movimentação não encontrada" });

            if (entrada.DeletedAt != null)
                return BadRequest(new { message = "Esta movimentação já foi excluída anteriormente." });

            var produto = await context.Produtos
                .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {entrada.ProdutoId}")
                .FirstOrDefaultAsync();

            if (produto != null)
            {
                var novoEstoque = produto.QtdEstoque + (entrada.Saida ? entrada.Qtd : -entrada.Qtd);

                if (novoEstoque < 0)
                    return BadRequest(new
                    {
                        message =
                            "Não é possível deletar esta movimentação, pois o estoque do produto ficaria negativo."
                    });

                produto.QtdEstoque = novoEstoque;
                context.Produtos.Update(produto);
            }

            entrada.DeletedAt = DateTime.UtcNow;
            context.Entradas.Update(entrada);

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { message = "Movimentação deletada com sucesso e estoque estornado!" });
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}