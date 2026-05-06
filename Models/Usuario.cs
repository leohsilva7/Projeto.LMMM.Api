using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    // Atributo para garantir que o email seja único no banco de dados
    [Index(nameof(Email), IsUnique = true)]
    public class Usuario : ISoftDeletable
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Email { get; set; }
        public string Senha { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; }
    }
}
