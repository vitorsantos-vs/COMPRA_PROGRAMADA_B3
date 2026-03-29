using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProventosController : ControllerBase
    {
        private readonly IClienteRepository _clienteRepo;
        private readonly ICustodiaRepository _custodiaRepo;

        public ProventosController(IClienteRepository clienteRepo, ICustodiaRepository custodiaRepo)
        {
            _clienteRepo = clienteRepo;
            _custodiaRepo = custodiaRepo;
        }

        [HttpPost("processar")]
        public async Task<IActionResult> ProcessarProventosDoDia()
        {
            try
            {
                var pastaCotacoes = Path.Combine(Directory.GetCurrentDirectory(), "cotacoes");
                var arquivosProventos = Directory.GetFiles(pastaCotacoes, "PROVENTOS_*.json");

                if (!arquivosProventos.Any())
                    return Ok(new { Mensagem = "Nenhum arquivo de proventos encontrado para hoje." });

                // Pega o arquivo mais recente
                var arquivo = arquivosProventos.OrderByDescending(f => f).First();
                var jsonString = await System.IO.File.ReadAllTextAsync(arquivo);

                var proventosDoDia = JsonSerializer.Deserialize<List<ProventoDto>>(jsonString);
                if (proventosDoDia == null || !proventosDoDia.Any()) return BadRequest("Arquivo de proventos vazio.");

                var clientes = await _clienteRepo.ObterClientesAtivosAsync();
                var pagamentosRealizados = new List<string>();

                foreach (var cliente in clientes)
                {
                    var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(cliente.Id);
                    if (contaFilhote == null) continue;

                    var custodias = await _custodiaRepo.ObterCustodiaFilhoteAsync(contaFilhote.Id);

                    decimal totalRecebidoNoDia = 0;

                    foreach (var custodia in custodias)
                    {
                        var provento = proventosDoDia.FirstOrDefault(p => p.Ticker == custodia.Ticker);
                        if (provento != null && custodia.Quantidade > 0)
                        {
                            var valorBruto = custodia.Quantidade * provento.ValorPorCota;

                            // Regra B3: JCP tem 15% de IR retido na fonte. Dividendo é isento.
                            var valorLiquido = provento.Tipo == "JCP" ? valorBruto * 0.85m : valorBruto;

                            totalRecebidoNoDia += valorLiquido;

                            pagamentosRealizados.Add($"Cliente {cliente.Id} recebeu R$ {valorLiquido:F2} de {provento.Tipo} da {custodia.Ticker} ({custodia.Quantidade} cotas).");
                        }
                    }

                    if (totalRecebidoNoDia > 0)
                    {
                        var contaCorrente = await _clienteRepo.ObterContaCorrenteAsync(cliente.Id);
                        decimal saldoAtual = contaCorrente?.Saldo ?? 0;

                        await _clienteRepo.AtualizarSaldoContaCorrenteAsync(cliente.Id, saldoAtual + totalRecebidoNoDia);
                    }
                }

                return Ok(new
                {
                    Mensagem = "Proventos processados e depositados nas contas com sucesso!",
                    Resumo = pagamentosRealizados
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = ex.Message });
            }
        }
    }

    public class ProventoDto
    {
        public string Ticker { get; set; } = string.Empty;
        public decimal ValorPorCota { get; set; }
        public string Tipo { get; set; } = string.Empty;
    }
}