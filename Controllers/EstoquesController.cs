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
    public class EstoquesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EstoquesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<List<EntradaDto>>> GetEntradas([FromQuery] PaginationFilter filter)
        {
            PaginationFilter validFilter = new PaginationFilter(filter.PageNumber, filter.PageSize);

            IQueryable<EntradaDto> entradas = _context.Entradas
                .Include(e => e.Produto)
                .Select(e => new EntradaDto
                {
                    NomeProduto = e.Produto.Nome,
                    NomeFornecedor = e.Produto.Fornecedor.Nome,
                    DataHora = e.DataHora,
                    Qtd = e.Qtd,
                    Valor = e.Valor,
                    Saida = e.Saida,
                    Motivo = e.Motivo,
                    CreatedAt = e.CreatedAt,
                });

            PagedResponse<EntradaDto> response = await entradas.ToPagedResponseAsync(validFilter.PageNumber, validFilter.PageSize);
            return StatusCode(200, new { response });
        }
        [HttpGet("{id}")]
        public async Task<ActionResult<EntradaDto>> GetEntradaById (int id)
        {
            Entrada? entrada = await _context.Entradas
                .Include(e => e.Produto)
                .Include(e => e.Produto.Fornecedor)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (entrada == null) 
            {
                return NotFound(new { message = "Movimentação de Estoque Não Encontrada" });
            }
            EntradaDto entradaResponse = new EntradaDto
            {
                NomeProduto = entrada.Produto.Nome,
                NomeFornecedor = entrada.Produto.Fornecedor.Nome,
                DataHora = entrada.DataHora,
                Qtd = entrada.Qtd,
                Valor = entrada.Valor,
                Saida = entrada.Saida,
                Motivo = entrada.Motivo,
                CreatedAt = entrada.CreatedAt,
            };
            return Ok(entradaResponse);
        }
        [HttpPost]
        public async Task<IActionResult> CreateEntrada(CriarEntradaDto dto)
        {
            // Inicia a transação para garantir atomicidade
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Lock Pessimista: Evita Race Conditions travando a linha até o fim da transação.
                // NOTA: Se usar SQL Server, use WITH (UPDLOCK). Se for PostgreSQL/MySQL, use FOR UPDATE.
                var produto = await _context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {dto.ProdutoId}")
                    .FirstOrDefaultAsync();

                if (produto == null)
                {
                    return StatusCode(404, new { message = "Produto não encontrado" });
                }

                // Validação de estoque para saídas
                if (dto.Saida && dto.Qtd > produto.QtdEstoque)
                {
                    return BadRequest(new { errors = new { Qtd = $"Estoque Insuficiente. Estoque Atual: {produto.QtdEstoque}" } });
                }

                Entrada entrada = new Entrada
                {
                    ProdutoId = dto.ProdutoId,
                    DataHora = dto.DataHora,
                    Qtd = dto.Qtd,
                    Valor = dto.Valor,
                    Saida = dto.Saida,
                    Motivo = dto.Motivo,
                    CreatedAt = DateTime.Now,
                };

                // Atualiza o estoque dependendo se é Entrada ou Saída
                if (dto.Saida)
                    produto.QtdEstoque -= dto.Qtd;
                else
                    produto.QtdEstoque += dto.Qtd;

                _context.Produtos.Update(produto);
                _context.Entradas.Add(entrada);
                await _context.SaveChangesAsync();

                string responseMessage = "Movimentação Adicionada com Sucesso!";

                // Assumindo que seu modelo Produto tem uma propriedade EstoqueMinimo
                if (produto.QtdEstoque <= produto.EstoqueMin)
                {
                    responseMessage = "Movimentação Adicionada com Sucesso. ATENÇÃO: O ESTOQUE ATINGIU OU ESTÁ ABAIXO DO LIMITE MÍNIMO";
                }

                // Confirma as alterações
                await transaction.CommitAsync();

                return StatusCode(201, new { message = responseMessage});
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw; // Deixe o middleware de tratamento de erros global capturar ou retorne um 500.
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEntrada(int id, CriarEntradaDto dto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Busca a movimentação original sem rastreamento para podermos comparar os valores
                var movimentacaoAntiga = await _context.Entradas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

                if (movimentacaoAntiga == null)
                    return StatusCode(404, new { message = "Movimentação não encontrada" });

                // Busca e faz o lock do produto original
                var produtoAntigo = await _context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {movimentacaoAntiga.ProdutoId}")
                    .FirstOrDefaultAsync();

                if (produtoAntigo == null) return NotFound(new { message = "Produto Não Encontrado" });

                // Reverte a movimentação antiga
                if (movimentacaoAntiga.Saida)
                    produtoAntigo.QtdEstoque += movimentacaoAntiga.Qtd;
                else
                    produtoAntigo.QtdEstoque -= movimentacaoAntiga.Qtd;

                _context.Produtos.Update(produtoAntigo);
                await _context.SaveChangesAsync(); // Salva a reversão antes de aplicar a nova

                // Define qual produto será atualizado (pode ser o mesmo ou um novo)
                Produto produtoParaAtualizar;
                if (movimentacaoAntiga.ProdutoId == dto.ProdutoId)
                {
                    produtoParaAtualizar = produtoAntigo;
                }
                else
                {
                    // Faz o lock do novo produto, caso a movimentação tenha trocado de produto
                    produtoParaAtualizar = await _context.Produtos
                        .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {dto.ProdutoId}")
                        .FirstOrDefaultAsync();

                    if (produtoParaAtualizar == null)
                        return StatusCode(404, new { message = "Novo Produto não encontrado" });
                }

                // Valida limite de estoque para o novo cenário
                if (dto.Saida && dto.Qtd > produtoParaAtualizar.QtdEstoque)
                {
                    return BadRequest(new { errors = new { Qtd = $"Estoque Insuficiente. Estoque Atual: {produtoParaAtualizar.QtdEstoque}" } });
                }

                // Aplica a nova movimentação
                if (dto.Saida)
                    produtoParaAtualizar.QtdEstoque -= dto.Qtd;
                else
                    produtoParaAtualizar.QtdEstoque += dto.Qtd;

                _context.Produtos.Update(produtoParaAtualizar);

                // Atualiza a entidade de movimentação
                var entradaParaAtualizar = await _context.Entradas.FindAsync(id);
                if (entradaParaAtualizar == null) return NotFound(new { message = "Movimentação Não Encontrada" });

                entradaParaAtualizar.ProdutoId = dto.ProdutoId;
                entradaParaAtualizar.DataHora = dto.DataHora;
                entradaParaAtualizar.Qtd = dto.Qtd;
                entradaParaAtualizar.Valor = dto.Valor;
                entradaParaAtualizar.Saida = dto.Saida;
                entradaParaAtualizar.Motivo = dto.Motivo;

                _context.Entradas.Update(entradaParaAtualizar);
                await _context.SaveChangesAsync();

                string responseMessage = "Movimentação Atualizada com Sucesso!";
                if (produtoParaAtualizar.QtdEstoque <= produtoParaAtualizar.EstoqueMin)
                {
                    responseMessage = "Movimentação Atualizada com Sucesso. ATENÇÃO: O ESTOQUE ATINGIU OU ESTÁ ABAIXO DO LIMITE MÍNIMO";
                }

                await transaction.CommitAsync();

                return StatusCode(200, new { message = responseMessage});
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
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var entrada = await _context.Entradas.FindAsync(id);
                if (entrada == null)
                {
                    return StatusCode(404, new { message = "Movimentação não encontrada" });
                }

                var produto = await _context.Produtos
                    .FromSqlInterpolated($"SELECT * FROM Produtos WITH (UPDLOCK) WHERE Id = {entrada.ProdutoId}")
                    .FirstOrDefaultAsync();

                if (produto != null)
                {
                    // Faz a operação inversa para restaurar o estoque
                    if (entrada.Saida)
                        produto.QtdEstoque += entrada.Qtd;
                    else
                        produto.QtdEstoque -= entrada.Qtd;

                    _context.Produtos.Update(produto);
                }

                entrada.DeletedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return StatusCode(200, new { message = "Movimentação deletada com sucesso" });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}