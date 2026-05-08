using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models
{
    [Index(nameof(Nome), IsUnique = true)]
    public class Categoria: ISoftDeletable
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public List<Produto>? Produtos { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DeletedAt { get; set; } = null;
    }
}
