using Microsoft.EntityFrameworkCore;

namespace Projeto.LMMM.Api.Models
{
    [Index(nameof(Telefone), IsUnique = true)]
    public class Funcionario
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public decimal Salario { get; set; }
        public DateOnly DataNascimento { get; set; }
        public DateOnly DataContrato { get; set; }
        public string Cargo { get; set; }
        public string Telefone { get; set; }
        public string Cep { get; set; }
        public string Numero { get; set; }
        public string? Complemento { get; set; }
        public string Rua { get; set; }
        public string Bairro { get; set; }
        public string Estado { get; set; }
        public List<Holerite>? Holerites { get; set; }
    }
}
