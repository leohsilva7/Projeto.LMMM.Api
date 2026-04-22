namespace Projeto.LMMM.Api.Models.DTOs
{
    public class ParceiroDto
    {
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
        public string Tipo { get; set; }
    }
}
