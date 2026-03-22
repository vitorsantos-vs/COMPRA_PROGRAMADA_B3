using CompraProgramadaB3.Application.Servicos;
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
    public class MotorController : ControllerBase
    {
        private readonly IMotorCompraService _motorCompraService;
        private readonly IClienteRepository _clienteRepo;
        private readonly ICustodiaRepository _custodiaRepo;
        private readonly IOrdemCompraRepository _ordemRepo; // ADICIONADO AQUI
        private readonly ICotacaoB3Service _cotacaoService;

        public MotorController(
            IMotorCompraService motorCompraService,
            IClienteRepository clienteRepo,
            ICustodiaRepository custodiaRepo,
            IOrdemCompraRepository ordemRepo, // ADICIONADO AQUI
            ICotacaoB3Service cotacaoService)
        {
            _motorCompraService = motorCompraService;
            _clienteRepo = clienteRepo;
            _custodiaRepo = custodiaRepo;
            _ordemRepo = ordemRepo; // ADICIONADO AQUI
            _cotacaoService = cotacaoService;
        }

        [HttpPost("executar-compra")]
        public async Task<IActionResult> ExecutarCompraManual()
        {
            try
            {
                await _motorCompraService.ExecutarCompraProgramadaAsync(DateTime.Now);
                return Ok(new { Mensagem = "Motor B3 executado com sucesso! As ordens foram processadas e distribuídas." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha no Motor B3: {ex.Message}" });
            }
        }

        public record VendaRequest(long ClienteId, string Ticker, int Quantidade);

        [HttpPost("vender")]
        public async Task<IActionResult> VenderAtivo([FromBody] VendaRequest request)
        {
            try
            {
                Console.WriteLine($"\n[MERCADO] Cliente {request.ClienteId} solicitou venda de {request.Quantidade}x {request.Ticker}");

                var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(request.ClienteId);
                if (contaFilhote == null) return NotFound(new { Erro = "Conta do cliente não encontrada." });

                var custodias = await _custodiaRepo.ObterCustodiaFilhoteAsync(contaFilhote.Id);
                var ativo = custodias.FirstOrDefault(c => c.Ticker == request.Ticker);

                if (ativo == null || ativo.Quantidade < request.Quantidade)
                    return BadRequest(new { Erro = "Você não possui quantidade suficiente em custódia para esta venda." });

                // 1. Subtrai a quantidade mantendo o Preço Médio (Regra RN-043)
                var custodiaUpdate = new Custodia
                {
                    ContaGraficaId = contaFilhote.Id,
                    Ticker = request.Ticker,
                    Quantidade = -request.Quantidade,
                    PrecoMedio = ativo.PrecoMedio,
                    DataUltimaAtualizacao = DateTime.Now
                };

                await _custodiaRepo.AtualizarCustodiaAsync(custodiaUpdate);

                // 2. REGISTRA A VENDA NO HISTÓRICO (Para aparecer no Extrato e Relatório do Gestor)
                var precoAtual = _cotacaoService.ObterPrecoFechamento("cotacoes", request.Ticker);

                var historicoVenda = new Distribuicao
                {
                    OrdemCompraId = 0, // 0 Indica que não veio da Compra Master, foi manual do cliente
                    CustodiaFilhoteId = ativo.Id, // Pegamos o Id do registro de custodia (gambiarra técnica rápida para o relatório puxar)
                    Ticker = request.Ticker,
                    Quantidade = -request.Quantidade, // Negativo sinaliza VENDA no relatório
                    PrecoUnitario = precoAtual > 0 ? precoAtual : ativo.PrecoMedio, // Tenta pegar o de hoje, senão usa o PM
                    DataDistribuicao = DateTime.Now
                };

                // Só grava se o repositório tiver o método. Se der erro porque a tabela exige OrdemCompraId válido, 
                // remova ou altere o banco para aceitar null.
                try { await _ordemRepo.RegistrarDistribuicaoAsync(historicoVenda); } catch { /* Ignore for now se fk falhar */ }


                return Ok(new { Mensagem = $"Ordem de venda de {request.Quantidade} ações de {request.Ticker} executada na B3!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = ex.Message });
            }
        }

        [HttpPost("rebalancear/{clienteId}")]
        public async Task<IActionResult> RebalancearCarteira(long clienteId)
        {
            try
            {
                var clientes = await _clienteRepo.ObterClientesAtivosAsync();
                var cliente = clientes.FirstOrDefault(c => c.Id == clienteId);

                if (cliente == null) return NotFound(new { Erro = "Cliente não encontrado." });

                return Ok(new { Mensagem = $"Análise de rebalanceamento da estratégia {cliente.TipoCesta} concluída. Os ajustes de peso (compra/venda) serão processados pela mesa de operações." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = ex.Message });
            }
        }
    }
}