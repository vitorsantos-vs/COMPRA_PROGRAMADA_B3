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
    public class ImpostoRendaController : ControllerBase
    {
        private readonly IOrdemCompraRepository _ordemRepo;

        public ImpostoRendaController(IOrdemCompraRepository ordemRepo)
        {
            _ordemRepo = ordemRepo;
        }

        [HttpGet("apuracao/{clienteId}/{ano}/{mes}")]
        public async Task<IActionResult> CalcularDarfMensal(long clienteId, int ano, int mes)
        {
            try
            {
                var vendas = (await _ordemRepo.ObterVendasMensaisAsync(clienteId, ano, mes)).ToList();

                var apuracao = new ApuracaoMensalIr
                {
                    MesAno = $"{mes:D2}/{ano}",
                    DetalhesVendas = vendas
                };

                foreach (var venda in vendas)
                {
                    apuracao.TotalVendido += venda.ValorTotalVenda;

                    if (venda.Lucro > 0)
                    {
                        apuracao.TotalLucro += venda.Lucro;
                    }
                }

                // REGRA DA RECEITA FEDERAL:
                if (apuracao.TotalVendido <= 20000)
                {
                    apuracao.Isento = true;
                    apuracao.ValorDarf = 0;
                }
                else
                {
                    apuracao.Isento = false;
                    // Alíquota de 15% sobre o lucro para operações normais (Swing Trade)
                    apuracao.ValorDarf = apuracao.TotalLucro * 0.15m;
                }

                return Ok(apuracao);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Erro = $"Falha ao apurar IR: {ex.Message}" });
            }
        }
    }
}