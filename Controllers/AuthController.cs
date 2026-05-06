using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Projeto.LMMM.Api.Data;
using Projeto.LMMM.Api.Models;
using Projeto.LMMM.Api.Models.DTOs;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Projeto.LMMM.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }
        private string CreateToken(Usuario usuario)
        {
            List<Claim> claims = new List<Claim>
            {
                new Claim("name", usuario.Nome),
            };
            SymmetricSecurityKey key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_configuration["JwtKey"]!)
                );
            SigningCredentials cred = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            JwtSecurityToken token = new JwtSecurityToken(
                    claims: claims,
                    signingCredentials: cred,
                    expires: DateTime.Now.AddHours(2)
                );
            string jwt = new JwtSecurityTokenHandler().WriteToken(token);
            return jwt;
        }
        [HttpPost("/auth/register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (await _context.Usuarios.AnyAsync(u => u.Email == dto.Email))
            {
                return StatusCode(400, new { message = "Requisição Inválida" });
            }
            Usuario newUsuario = new Usuario
            {
                Nome = dto.Nome,
                Email = dto.Email,
                Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
                CreatedAt = DateTime.Now
            };
            _context.Usuarios.Add(newUsuario);
            await _context.SaveChangesAsync();
            return StatusCode(201, new { message = "Usuário Cadastrado com Sucesso!" });
        }
        [HttpPost("/auth/login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            Usuario? usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (usuario == null || !BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.Senha))
            {
                return StatusCode(401, new { message = "Credenciais Inválidas ou Incorretas" });
            }
            string token = CreateToken(usuario);
            return StatusCode(200, new { token });
        }
    }
}
