using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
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

        public AuthController(IClienteRepository clienteRepo)
        {
            _clienteRepo = clienteRepo;
        }

        // ALTERADO: O Request agora exige que o Front-end envie o Perfil selecionado na Flag
        public record LoginRequest(string Cpf, string Senha, string Perfil);

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // 1. Busca o registro na tabela UsuariosLogin pelo CPF
            var usuario = await _clienteRepo.ObterLoginPorCpfAsync(request.Cpf);

            if (usuario == null)
                return Unauthorized(new { Erro = "Usuário não encontrado." });

            // 2. BLINDAGEM: Verifica se o Perfil selecionado na tela bate com o Perfil do banco
            // Ex: Se selecionou GESTOR mas o banco diz que é CLIENTE, barra aqui.
            if (usuario.Perfil.ToUpper() != request.Perfil.ToUpper())
                return Unauthorized(new { Erro = $"Acesso negado: Este usuário não possui perfil de {request.Perfil}." });

            // 3. Validação da Senha
            var senhaHash = GerarHash(request.Senha);

            if (usuario.SenhaHash != senhaHash)
                return Unauthorized(new { Erro = "Senha inválida." });

            // 4. Sucesso: Retorna os dados necessários para o Angular rotear
            return Ok(new
            {
                Mensagem = "Login realizado com sucesso!",
                Perfil = usuario.Perfil,
                ClienteId = usuario.ClienteId
            });
        }

        public record CadastroInvestidorRequest(string Nome, string Cpf, string Email, decimal ValorMensal, string TipoCesta, string Senha);

        [HttpPost("cadastro-investidor")]
        public async Task<IActionResult> CadastrarInvestidor([FromBody] CadastroInvestidorRequest request)
        {
            try
            {
                // 1. Verifica se o CPF já existe para evitar duplicidade
                var usuarioExistente = await _clienteRepo.ObterLoginPorCpfAsync(request.Cpf);
                if (usuarioExistente != null)
                    return BadRequest(new { Erro = "Já existe um usuário com este CPF." });

                // 2. Cadastra o Cliente na tabela principal
                var cliente = new Cliente
                {
                    Nome = request.Nome,
                    CPF = request.Cpf,
                    Email = request.Email,
                    ValorMensal = request.ValorMensal,
                    TipoCesta = request.TipoCesta
                };
                var clienteId = await _clienteRepo.CadastrarClienteAsync(cliente);

                // 3. Abre a Conta Filhote para ele receber as ações do Motor
                var numeroConta = $"FILHOTE-{clienteId.ToString().PadLeft(4, '0')}";
                await _clienteRepo.CriarContaGraficaAsync(clienteId, numeroConta, "FILHOTE");

                // 4. Salva a senha dele de forma segura (Hashed) vinculando ao Perfil CLIENTE
                var senhaHash = GerarHash(request.Senha);
                await _clienteRepo.CadastrarLoginAsync(request.Cpf, senhaHash, "CLIENTE", clienteId);

                return Ok(new { Mensagem = "Conta criada com sucesso! Você já pode fazer login." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao cadastrar: {ex.Message}" });
            }
        }

        // Método privado de segurança: Transforma a senha "123" em uma string alfanumérica ilegível (SHA256)
        private string GerarHash(string senha)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(senha);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}