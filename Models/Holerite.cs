using Microsoft.EntityFrameworkCore;

namespace Projeto.LMMM.Api.Models
{
    [Index(nameof(FuncionarioId), nameof(Referencia), IsUnique = true)]
    public class Holerite
    {
        public int Id { get; set; }
        public int FuncionarioId { get; set; }
        public Funcionario? Funcionario { get; set; }
        public decimal SalarioBase { get; set; }
        public DateOnly Referencia { get; set; }
        public int HoraExtra { get; set; }
        public decimal INSS { get; set; }
        public decimal IRRF { get; set; }
        public decimal Beneficios { get; set; }
        public decimal Outros { get; set; }
        public decimal SalarioLiquido { get; set; }
    }
}
