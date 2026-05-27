using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;

namespace Projeto.LMMM.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(AppDbContext context, IConfiguration configuration) : ControllerBase
{
    private string CreateToken(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new("name", usuario.Nome)
        };
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuration["JwtKey"]!)
        );
        var cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: claims,
            signingCredentials: cred,
            expires: DateTime.Now.AddHours(2)
        );
        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return jwt;
    }

    [HttpPost("/api/Auth/register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        if (await context.Usuarios.AnyAsync(u => u.Email == dto.Email))
            return StatusCode(400, new { message = "Requisição Inválida" });
        var newUsuario = new Usuario
        {
            Nome = dto.Nome,
            Email = dto.Email,
            Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
            CreatedAt = DateTime.Now
        };
        context.Usuarios.Add(newUsuario);
        await context.SaveChangesAsync();
        return StatusCode(201, new { message = "Usuário Cadastrado com Sucesso!" });
    }

    [HttpPost("/api/Auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (usuario == null || !BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.Senha))
            return StatusCode(401, new { message = "Credenciais Inválidas ou Incorretas" });
        var token = CreateToken(usuario);
        return StatusCode(200, new { token });
    }
}