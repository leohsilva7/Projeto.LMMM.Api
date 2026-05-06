using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class FuncionarioDto
    {
        [Required]
        public string Nome { get; set; }
        [Required]
        public decimal Salario { get; set; }
        [Required]
        public DateOnly DataNascimento { get; set; }
        [Required]
        public string Cargo { get; set; }
        [Required]
        public string Telefone { get; set; }
        [Required]
        public string Cep { get; set; }
        [Required]
        public string Numero { get; set; }

        [Required]
        public DateOnly DataContrato { get; set; }
        public string? Complemento { get; set; }
        [Required]
        public string Rua { get; set; }
        [Required]
        public string Bairro { get; set; }
        [Required]
        public string Estado { get; set; }
        public bool Ativo { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}