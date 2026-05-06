using Microsoft.EntityFrameworkCore;

namespace Projeto.LMMM.Api.Models
{
    // Atributos para garantir que o email e o documento sejam únicos no banco de dados
    [Index(nameof(Email), IsUnique = true)]
    [Index(nameof(Documento), IsUnique = true)]
    [Index(nameof(Numero), IsUnique = true)]
    // Essa model identifica um parceiro de negócio, como um fornecedor ou cliente.
    public class Parceiro
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Email { get; set; }

        // Campo para o CPF ou CNPJ
        public string Documento { get; set; }
        public string Telefone { get; set; }
        public string Cep { get; set; }
        public string Numero { get; set; }
        public string? Complemento { get; set; }
        public string Rua { get; set; }
        public string Bairro { get; set; }
        public string Estado { get; set; }
        public bool Fornecedor { get; set; }
        public List<Produto>? Produtos { get; set; }
    }
}
