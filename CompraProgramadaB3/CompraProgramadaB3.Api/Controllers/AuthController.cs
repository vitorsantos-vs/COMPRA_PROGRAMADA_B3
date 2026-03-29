using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IClienteRepository _clienteRepo;
        private readonly IConfiguration _config; // ADICIONADO: Para ler o appsettings.json

        public AuthController(IClienteRepository clienteRepo, IConfiguration config)
        {
            _clienteRepo = clienteRepo;
            _config = config;
        }

        public record LoginRequest(string Cpf, string Senha, string Perfil);

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // 1. Busca o registro na tabela UsuariosLogin pelo CPF
            var usuario = await _clienteRepo.ObterLoginPorCpfAsync(request.Cpf);

            if (usuario == null)
                return Unauthorized(new { Erro = "Usuário não encontrado." });

            // 2. BLINDAGEM: Verifica se o Perfil selecionado na tela bate com o Perfil do banco
            if (usuario.Perfil.ToUpper() != request.Perfil.ToUpper())
                return Unauthorized(new { Erro = $"Acesso negado: Este usuário não possui perfil de {request.Perfil}." });

            // 3. Validação da Senha
            var senhaHash = GerarHash(request.Senha);

            if (usuario.SenhaHash != senhaHash)
                return Unauthorized(new { Erro = "Senha inválida." });

            // 4. GERAÇÃO DO CRACHÁ JWT (O TOKEN SECRETO)
            var tokenHandler = new JwtSecurityTokenHandler();
            var chaveSecreta = Encoding.ASCII.GetBytes(_config["Jwt:Key"]);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Role, usuario.Perfil),
                    new Claim("ClienteId", usuario.ClienteId?.ToString() ?? "0")
                }),
                Expires = DateTime.UtcNow.AddHours(2), // O crachá vale por 2 horas
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(chaveSecreta), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(descriptor);
            var tokenString = tokenHandler.WriteToken(token);

            // 5. Sucesso: Retorna os dados originais + O Token JWT
            return Ok(new
            {
                Mensagem = "Login realizado com sucesso!",
                Perfil = usuario.Perfil,
                ClienteId = usuario.ClienteId,
                Token = tokenString // <-- O Angular vai pegar isso aqui e guardar no LocalStorage
            });
        }

        public record CadastroInvestidorRequest(string Nome, string Cpf, string Email, decimal ValorMensal, string TipoCesta, string Senha);

        [HttpPost("cadastro-investidor")]
        public async Task<IActionResult> CadastrarInvestidor([FromBody] CadastroInvestidorRequest request)
        {
            try
            {
                var usuarioExistente = await _clienteRepo.ObterLoginPorCpfAsync(request.Cpf);
                if (usuarioExistente != null)
                    return BadRequest(new { Erro = "Já existe um usuário com este CPF." });

                var cliente = new Cliente
                {
                    Nome = request.Nome,
                    CPF = request.Cpf,
                    Email = request.Email,
                    ValorMensal = request.ValorMensal,
                    TipoCesta = request.TipoCesta
                };
                var clienteId = await _clienteRepo.CadastrarClienteAsync(cliente);

                var numeroConta = $"FILHOTE-{clienteId.ToString().PadLeft(4, '0')}";
                await _clienteRepo.CriarContaGraficaAsync(clienteId, numeroConta, "FILHOTE");

                var senhaHash = GerarHash(request.Senha);
                await _clienteRepo.CadastrarLoginAsync(request.Cpf, senhaHash, "CLIENTE", clienteId);

                return Ok(new { Mensagem = "Conta criada com sucesso! Você já pode fazer login." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao cadastrar: {ex.Message}" });
            }
        }

        private string GerarHash(string senha)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(senha);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}