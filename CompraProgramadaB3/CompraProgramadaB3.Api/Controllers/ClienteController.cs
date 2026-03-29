using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClienteController : ControllerBase
    {
        private readonly IClienteRepository _clienteRepo;
        private readonly IContaCorrenteRepository _contaCorrenteRepo;
        private readonly ICustodiaRepository _custodiaRepo;
        private readonly ICotacaoB3Service _cotacaoService; // ADICIONADO

        public ClienteController(
            IClienteRepository clienteRepo,
            IContaCorrenteRepository contaCorrenteRepo,
            ICustodiaRepository custodiaRepo,
            ICotacaoB3Service cotacaoService) // ADICIONADO
        {
            _clienteRepo = clienteRepo;
            _contaCorrenteRepo = contaCorrenteRepo;
            _custodiaRepo = custodiaRepo;
            _cotacaoService = cotacaoService; // ADICIONADO
        }

        public record AdesaoRequest(string Nome, string Cpf, string Email, decimal ValorMensal, decimal SaldoInicial, string TipoCesta);

        [HttpPost("aderir")]
        public async Task<IActionResult> Aderir([FromBody] AdesaoRequest request)
        {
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

            if (request.SaldoInicial > 0)
            {
                // await _contaCorrenteRepo.AtualizarSaldoAsync(clienteId, request.SaldoInicial);
            }

            return Ok(new { Mensagem = "Cliente cadastrado com sucesso!", ClienteId = clienteId, NumeroConta = numeroConta });
        }

        [HttpPost("{clienteId}/movimentar-saldo")]
        public async Task<IActionResult> MovimentarSaldo(long clienteId, [FromQuery] decimal valor)
        {
            return Ok(new { Mensagem = "Funcionalidade de saldo isolada temporariamente para evitar falha no banco." });
        }

        [HttpGet("{clienteId}/carteira")]
        public async Task<IActionResult> ConsultarCarteira(long clienteId)
        {
            try
            {
                var todosClientes = await _clienteRepo.ObterClientesAtivosAsync();
                var clienteAtual = todosClientes.FirstOrDefault(c => c.Id == clienteId);

                var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(clienteId);
                if (contaFilhote == null) return NotFound(new { Erro = "Cliente não encontrado ou sem conta ativa." });

                var custodias = await _custodiaRepo.ObterCustodiaFilhoteAsync(contaFilhote.Id);

                return Ok(new
                {
                    ClienteId = clienteId,
                    NomeCliente = clienteAtual?.Nome ?? "Investidor",
                    Estrategia = clienteAtual?.TipoCesta ?? "PADRAO",
                    AporteMensal = clienteAtual?.ValorMensal ?? 0,
                    SaldoContaCorrente = 0,
                    Ativos = custodias.Select(c =>
                    {
                        // BUSCA O PREÇO NO ARQUIVO B3 MOCKADO
                        var cotacaoAtual = _cotacaoService.ObterPrecoFechamento("cotacoes", c.Ticker);
                        if (cotacaoAtual <= 0) cotacaoAtual = c.PrecoMedio; // Fallback de segurança

                        var valorAtual = c.Quantidade * cotacaoAtual;
                        var valorInvestido = c.Quantidade * c.PrecoMedio;
                        var pl = valorAtual - valorInvestido;

                        return new
                        {
                            Ticker = c.Ticker,
                            Quantidade = c.Quantidade,
                            PrecoMedio = c.PrecoMedio,
                            CotacaoAtual = cotacaoAtual,
                            TotalInvestido = valorInvestido,
                            ValorAtual = valorAtual,
                            LucroPrejuizo = pl,
                            DataUltimaCompra = c.DataUltimaAtualizacao
                        };
                    })
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Erro ao ler carteira: {ex.Message}" });
            }
        }

        [HttpGet("{clienteId}/extrato")]
        public async Task<IActionResult> ConsultarExtrato(long clienteId, [FromServices] Microsoft.Extensions.Configuration.IConfiguration config)
        {
            try
            {
                using var conn = new MySqlConnector.MySqlConnection(config.GetConnectionString("DefaultConnection"));
                var sql = @"
                    SELECT 
                        d.DataDistribuicao as DataExecucao,
                        CASE WHEN d.Quantidade > 0 THEN 'COMPRA' ELSE 'VENDA' END as Operacao,
                        d.Ticker, 
                        ABS(d.Quantidade) as Quantidade, 
                        d.PrecoUnitario as Preco
                    FROM Distribuicoes d
                    INNER JOIN Custodias cu ON d.CustodiaFilhoteId = cu.Id
                    INNER JOIN ContasGraficas cg ON cu.ContaGraficaId = cg.Id
                    WHERE cg.ClienteId = @ClienteId
                    ORDER BY d.DataDistribuicao DESC LIMIT 50";

                var extrato = await Dapper.SqlMapper.QueryAsync<object>(conn, sql, new { ClienteId = clienteId });
                return Ok(extrato);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Erro ao gerar extrato: {ex.Message}" });
            }
        }
    }
}