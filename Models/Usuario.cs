using Microsoft.EntityFrameworkCore;

namespace Projeto.LMMM.Api.Models
{
    // Atributo para garantir que o email seja único no banco de dados
    [Index(nameof(Email), IsUnique = true)]
    public class Usuario
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Email { get; set; }
        public string Senha { get; set; }
    }
}
