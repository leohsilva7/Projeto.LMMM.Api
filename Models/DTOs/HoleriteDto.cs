using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Projeto.LMMM.Api.Models.DTOs;

public class HoleriteDto
{
    public int Id { get; set; }
    [Required] public string NomeFuncionario { get; set; }

    [Required] public DateTime MesReferencia { get; set; }

    [Required] public decimal SalarioBase { get; set; }

    public int HorasExtra { get; set; }
    public decimal INSS { get; set; }
    public decimal IRRF { get; set; }
    public decimal Beneficios { get; set; }
    public decimal Outros { get; set; }
    public int FuncionarioId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Status Status { get; set; }

    public decimal SalarioLiquido { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateHoleriteDto
{
    [Required] public int FuncionarioId { get; set; }

    [Required] public DateTime MesReferencia { get; set; }

    public int HorasExtra { get; set; }
    public decimal INSS { get; set; }
    public decimal IRRF { get; set; }
    public decimal Beneficios { get; set; }
    public decimal Outros { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Status Status { get; set; }

    [Required] public DateTime DataPagamento { get; set; }

    [Required] public DateTime DataVencimento { get; set; }
}