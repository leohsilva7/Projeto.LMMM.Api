using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    public class Holerite : ISoftDeletable
    {
        public int Id { get; set; }
        public int FuncionarioId { get; set; }
        public Funcionario? Funcionario { get; set; }
        public decimal SalarioBase { get; set; }
        public DateTime Referencia { get; set; }
        public int HoraExtra { get; set; }
        public decimal INSS { get; set; }
        public decimal IRRF { get; set; }
        public decimal Beneficios { get; set; }
        public decimal Outros { get; set; }
        public decimal SalarioLiquido { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; }
    }
}