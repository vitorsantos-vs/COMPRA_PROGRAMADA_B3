using System;
using System.Linq;
using System.Threading.Tasks;
using CompraProgramadaB3.Application.Commands;
using CompraProgramadaB3.Application.Queries;
using CompraProgramadaB3.Application.Servicos;
using CompraProgramadaB3.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Dapper;
using MySqlConnector;

namespace CompraProgramadaB3.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IMotorCompraService _motorCompraService;
        private readonly IObterCestaAtualQuery _obterCestaAtualQuery;
        private readonly IAtualizarCestaCommand _atualizarCestaCommand;
        private readonly IConfiguration _config;
        private readonly ICotacaoB3Service _cotacaoB3Service;
        private readonly IAtivoB3Repository _ativoB3Repo;

        public AdminController(
            IMotorCompraService motorCompraService,
            IObterCestaAtualQuery obterCestaAtualQuery,
            IAtualizarCestaCommand atualizarCestaCommand,
            IConfiguration config,
            ICotacaoB3Service cotacaoB3Service,
            IAtivoB3Repository ativoB3Repo)
        {
            _motorCompraService = motorCompraService;
            _obterCestaAtualQuery = obterCestaAtualQuery;
            _atualizarCestaCommand = atualizarCestaCommand;
            _config = config;
            _cotacaoB3Service = cotacaoB3Service;
            _ativoB3Repo = ativoB3Repo;
        }

        [HttpPost("disparar-motor-v2")]
        public async Task<IActionResult> ForcarMotor()
        {
            try
            {
                Console.WriteLine("\n[ADMIN API V2] Botão vermelho clicado. Iniciando motor manual...");
                await _motorCompraService.ExecutarCompraProgramadaAsync(DateTime.Now);
                Console.WriteLine("[ADMIN API V2] Motor finalizou a execução manual.\n");
                return Ok(new { mensagem = "Motor V2 executado com sucesso!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERRO CRÍTICO NO MOTOR] {ex.Message}");
                return StatusCode(500, new { Erro = ex.Message });
            }
        }

        [HttpPost("atualizar-cesta")]
        public async Task<IActionResult> AtualizarCesta([FromBody] NovaCestaRequest request)
        {
            try
            {
                await _atualizarCestaCommand.ExecutarAsync(request);
                return Ok(new { Mensagem = "Nova cesta de investimentos ativada com sucesso!" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Erro = ex.Message });
            }
        }

        // NOVO ENDPOINT: Rota para o Angular buscar e montar a vitrine da Cesta Padrão
        [HttpGet("obter-cesta-atual")]
        public async Task<IActionResult> ObterCestaAtual()
        {
            try
            {
                var cesta = await _obterCestaAtualQuery.ExecutarAsync();

                // Se a cesta não tiver itens, retorna um status 204 (No Content) ou a cesta vazia
                if (cesta == null || cesta.CestaId == 0)
                    return Ok(null);

                return Ok(cesta);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao buscar cesta atual: {ex.Message}" });
            }
        }

        [HttpGet("historico-ordens")]
        public async Task<IActionResult> GetHistorico()
        {
            using var conn = new MySqlConnection(_config.GetConnectionString("DefaultConnection"));
            var sql = @"
                SELECT 
                    c.Nome as NomeCliente,
                    CASE WHEN c.TipoCesta = 'PERSONALIZADA' THEN 'VIP' ELSE 'PADRÃO' END as TipoEstrategia,
                    d.Ticker, 
                    d.Quantidade, 
                    d.PrecoUnitario, 
                    d.DataDistribuicao as DataExecucao 
                FROM Distribuicoes d
                INNER JOIN Custodias cu ON d.CustodiaFilhoteId = cu.Id
                INNER JOIN ContasGraficas cg ON cu.ContaGraficaId = cg.Id
                INNER JOIN Clientes c ON cg.ClienteId = c.Id
                ORDER BY d.DataDistribuicao DESC LIMIT 50";

            var historico = await conn.QueryAsync<object>(sql);
            return Ok(historico);
        }

        [HttpPost("sincronizar-ativos-b3")]
        public async Task<IActionResult> SincronizarAtivosB3()
        {
            try
            {
                await _cotacaoB3Service.SincronizarBaseDeAtivosAsync();
                return Ok(new { Mensagem = "Sincronização do arquivo COTAHIST concluída. A tabela AtivosDisponiveis foi atualizada." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao sincronizar ativos: {ex.Message}" });
            }
        }

        [HttpGet("ativos-disponiveis")]
        public async Task<IActionResult> ObterAtivosDisponiveis()
        {
            try
            {
                var ativos = await _ativoB3Repo.ObterTodosAtivosAsync();
                return Ok(ativos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = ex.Message });
            }
        }

        [HttpGet("clientes-personalizados")]
        public async Task<IActionResult> ObterClientesPersonalizados([FromServices] IClienteRepository clienteRepo)
        {
            try
            {
                var clientes = await clienteRepo.ObterClientesPersonalizadosAsync();

                var resultado = clientes.Select(c => new
                {
                    c.Id,
                    c.Nome,
                    c.CPF,
                    c.ValorMensal
                });

                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao buscar clientes VIP: {ex.Message}" });
            }
        }

        [HttpPost("salvar-cesta-vip")]
        public async Task<IActionResult> SalvarCestaVip([FromBody] CompraProgramadaB3.Application.Commands.SalvarCestaVipRequest request, [FromServices] IClienteRepository clienteRepo)
        {
            try
            {
                if (request.Itens == null || !request.Itens.Any())
                    return BadRequest(new { Erro = "A cesta precisa ter pelo menos um ativo." });

                var soma = request.Itens.Sum(i => i.Percentual);
                if (soma != 100m)
                    return BadRequest(new { Erro = $"A soma dos percentuais deve ser 100%. Atual: {soma}%" });

                var itensParaSalvar = request.MapearParaDominio();
                await clienteRepo.SalvarCestaVipAsync(request.ClienteId, itensParaSalvar);

                return Ok(new { Mensagem = "Estratégia VIP salva com sucesso!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao salvar cesta VIP: {ex.Message}" });
            }
        }

        [HttpGet("cesta-vip/{clienteId}")]
        public async Task<IActionResult> ObterCestaVip(long clienteId, [FromServices] IClienteRepository clienteRepo)
        {
            try
            {
                var itens = await clienteRepo.ObterCestaVipAsync(clienteId);
                return Ok(itens);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao buscar cesta VIP: {ex.Message}" });
            }
        }

        [HttpGet("clientes-ativos-geral")]
        public async Task<IActionResult> ObterTodosClientesAtivos([FromServices] IClienteRepository clienteRepo)
        {
            try
            {
                var clientes = await clienteRepo.ObterClientesAtivosAsync();
                return Ok(clientes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = ex.Message });
            }
        }
    }
}