using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs;

public class RecebimentoDto
{
    public int Id { get; set; }
    [Required] public decimal Valor { get; set; }

    [Required] public string Descricao { get; set; }

    [Required] public DateTime DataRecebimento { get; set; }
}