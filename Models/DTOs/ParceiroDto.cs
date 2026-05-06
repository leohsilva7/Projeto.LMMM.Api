using System.ComponentModel.DataAnnotations;

namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ParceiroDto
    {
        [Required]
        public string Nome { get; set; }
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        // Campo para o CPF ou CNPJ
        [Required]
        public string Documento { get; set; }
        [Required]
        [Phone]
        public string Telefone { get; set; }
        [Required]
        public string Cep { get; set; }
        [Required]
        public string Numero { get; set; }
        public string? Complemento { get; set; }
        [Required]
        public string Rua { get; set; }
        [Required]
        public string Bairro { get; set; }
        [Required]
        public string Estado { get; set; }
        [Required]
        public bool Fornecedor { get; set; }
        public bool Ativo { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}