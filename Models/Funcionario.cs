using Microsoft.EntityFrameworkCore;
using Projeto.LMMM.Api.Interfaces;

namespace Projeto.LMMM.Api.Models;

[Index(nameof(Nome))]
[Index(nameof(Email), IsUnique = true)]
[Index(nameof(Cpf), IsUnique = true)]
public class Funcionario : ISoftDeletable
{
    public int Id { get; set; }
    public string Nome { get; set; }
    public decimal Salario { get; set; }
    public DateOnly DataNascimento { get; set; }
    public DateOnly DataContrato { get; set; }
    public string Cargo { get; set; }
    public string Cpf { get; set; }
    public string Email { get; set; }
    public string Telefone { get; set; }
    public string Cep { get; set; }
    public string Numero { get; set; }
    public string? Complemento { get; set; }
    public string Rua { get; set; }
    public string Bairro { get; set; }
    public string Estado { get; set; }
    public bool Ativo { get; set; } = true;
    public List<Holerite>? Holerites { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? DeletedAt { get; set; }
}