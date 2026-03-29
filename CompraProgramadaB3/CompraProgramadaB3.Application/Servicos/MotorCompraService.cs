using CompraProgramadaB3.Application.Queries;
using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Application.Servicos
{
    public class MotorCompraService : IMotorCompraService
    {
        private readonly IClienteRepository _clienteRepo;
        private readonly ICustodiaRepository _custodiaRepo;
        private readonly IOrdemCompraRepository _ordemRepo;
        private readonly ICotacaoB3Service _cotacaoService;
        private readonly IMensageriaService _mensageriaService;
        private readonly IObterCestaAtualQuery _obterCestaAtualQuery;

        public MotorCompraService(
            IClienteRepository clienteRepo,
            ICustodiaRepository custodiaRepo,
            IOrdemCompraRepository ordemRepo,
            ICotacaoB3Service cotacaoService,
            IMensageriaService mensageriaService,
            IObterCestaAtualQuery obterCestaAtualQuery)
        {
            _clienteRepo = clienteRepo;
            _custodiaRepo = custodiaRepo;
            _ordemRepo = ordemRepo;
            _cotacaoService = cotacaoService;
            _mensageriaService = mensageriaService;
            _obterCestaAtualQuery = obterCestaAtualQuery;
        }

        public async Task ExecutarCompraProgramadaAsync(DateTime dataReferencia)
        {
            if (dataReferencia.DayOfWeek == DayOfWeek.Saturday)
                dataReferencia = dataReferencia.AddDays(2);
            else if (dataReferencia.DayOfWeek == DayOfWeek.Sunday)
                dataReferencia = dataReferencia.AddDays(1);

            var clientes = await _clienteRepo.ObterClientesAtivosAsync();
            if (!clientes.Any()) throw new Exception("ERRO: Nenhum cliente ativo!");

            var contaMaster = await _clienteRepo.ObterContaMasterAsync();
            if (contaMaster == null) throw new Exception("ERRO: Conta MASTER não encontrada!");

            var cestaGlobalAtiva = await _obterCestaAtualQuery.ExecutarAsync();
            bool temCestaGlobal = cestaGlobalAtiva != null && cestaGlobalAtiva.Itens.Any();

            var demandasPorCliente = new List<DemandaCesta>();
            var saldosDisponiveis = new Dictionary<long, decimal>();
            var gastosPorCliente = new Dictionary<long, decimal>();

            Console.WriteLine("\n=== [RAIO-X DO CAIXA] PREPARANDO O DINHEIRO ===");

            foreach (var c in clientes)
            {
                // Busca a Conta Corrente do cliente
                var cc = await _clienteRepo.ObterContaCorrenteAsync(c.Id);
                decimal trocoAnterior = cc?.Saldo ?? 0;
                
                // O Poder de Compra = Aporte do Mês + Troco que estava parado
                decimal saldoParaComprar = c.ValorMensal + trocoAnterior;
                
                saldosDisponiveis[c.Id] = saldoParaComprar;
                gastosPorCliente[c.Id] = 0;

                Console.WriteLine($"-> Cliente {c.Id}: Aporte R$ {c.ValorMensal} + Troco R$ {trocoAnterior} = Caixa Total: R$ {saldoParaComprar}");

                if (saldoParaComprar <= 0) continue;

                if (c.TipoCesta == "PERSONALIZADA")
                {
                    var itensVip = await _clienteRepo.ObterCestaVipAsync(c.Id);
                    if (itensVip != null && itensVip.Any())
                    {
                        foreach (var item in itensVip)
                            demandasPorCliente.Add(new DemandaCesta { Cliente = c, Ticker = item.Ticker, Percentual = item.Percentual / 100m });
                    }
                }
                else
                {
                    if (temCestaGlobal)
                    {
                        foreach (var item in cestaGlobalAtiva.Itens)
                            demandasPorCliente.Add(new DemandaCesta { Cliente = c, Ticker = item.Ticker, Percentual = item.Percentual });
                    }
                }
            }

            if (!demandasPorCliente.Any()) return;

            bool comprouAlgo = false;
            var tickersAgrupados = demandasPorCliente.GroupBy(d => d.Ticker).ToList();

            foreach (var grupoTicker in tickersAgrupados)
            {
                var ticker = grupoTicker.Key;
                var precoFechamento = _cotacaoService.ObterPrecoFechamento("cotacoes", ticker);
                if (precoFechamento <= 0) continue;

                int qtdTotalComprar = 0;
                var mapQtdCliente = new Dictionary<long, int>();

                foreach (var demanda in grupoTicker)
                {
                    // Agora a fatia de compra é baseada no Saldo Disponível (Aporte + Troco)
                    var valorParaOCliente = saldosDisponiveis[demanda.Cliente.Id] * demanda.Percentual;
                    var qtd = (int)Math.Floor(valorParaOCliente / precoFechamento);

                    if (qtd > 0)
                    {
                        qtdTotalComprar += qtd;
                        mapQtdCliente[demanda.Cliente.Id] = qtd;
                    }
                }

                if (qtdTotalComprar <= 0) continue;

                long primeiraOrdemId = 0;
                
                var ordem = new OrdemCompra
                {
                    ContaMasterId = contaMaster.Id,
                    Ticker = ticker,
                    Quantidade = qtdTotalComprar,
                    PrecoUnitario = precoFechamento,
                    TipoMercado = "LOTE_FRAC",
                    DataExecucao = dataReferencia
                };
                primeiraOrdemId = await _ordemRepo.RegistrarOrdemCompraAsync(ordem);
                comprouAlgo = true;

                foreach (var demanda in grupoTicker)
                {
                    if (!mapQtdCliente.TryGetValue(demanda.Cliente.Id, out int qtdParaOCliente)) continue;

                    var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(demanda.Cliente.Id);
                    if (contaFilhote == null) continue;

                    var custodia = new Custodia
                    {
                        ContaGraficaId = contaFilhote.Id, Ticker = ticker, Quantidade = qtdParaOCliente, PrecoMedio = precoFechamento, DataUltimaAtualizacao = dataReferencia
                    };
                    var custodiaId = await _custodiaRepo.AtualizarCustodiaAsync(custodia);

                    await _ordemRepo.RegistrarDistribuicaoAsync(new Distribuicao
                    {
                        OrdemCompraId = primeiraOrdemId, CustodiaFilhoteId = custodiaId, Ticker = ticker, Quantidade = qtdParaOCliente, PrecoUnitario = precoFechamento, DataDistribuicao = dataReferencia
                    });

                    // REGISTRA O GASTO DESSE CLIENTE
                    var valorOperacao = qtdParaOCliente * precoFechamento;
                    gastosPorCliente[demanda.Cliente.Id] += valorOperacao;
                }
            }

            // --- PASSO 5: O FECHAMENTO DO CAIXA (O TROCO) ---
            Console.WriteLine("\n=== [FECHAMENTO DE CAIXA] SALVANDO O TROCO ===");
            foreach (var c in clientes)
            {
                if (saldosDisponiveis.ContainsKey(c.Id))
                {
                    decimal trocoQueSobrou = saldosDisponiveis[c.Id] - gastosPorCliente[c.Id];
                    await _clienteRepo.AtualizarSaldoContaCorrenteAsync(c.Id, trocoQueSobrou);
                    Console.WriteLine($"-> Cliente {c.Id}: Gastou R$ {gastosPorCliente[c.Id]} | Troco guardado: R$ {trocoQueSobrou}");
                }
            }
        }

        public async Task RebalancearCarteiraAsync(long clienteId)
        {
            var cliente = (await _clienteRepo.ObterClientesAtivosAsync()).FirstOrDefault(c => c.Id == clienteId);
            if (cliente == null) return;

            var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(clienteId);
            if (contaFilhote == null) return;

            var cc = await _clienteRepo.ObterContaCorrenteAsync(clienteId);
            decimal saldoCaixa = cc?.Saldo ?? 0; // O dinheiro disponível no rebalanceamento

            var custodiasDb = (await _custodiaRepo.ObterCustodiaFilhoteAsync(contaFilhote.Id)).ToList();
            var precosAtuais = new Dictionary<string, decimal>();

            // 1. O Patrimônio Real agora soma as Ações + O Dinheiro Livre no Caixa!
            decimal patrimonioReal = saldoCaixa; 

            foreach (var custodia in custodiasDb)
            {
                var precoRealHoje = _cotacaoService.ObterPrecoFechamento("cotacoes", custodia.Ticker);
                if (precoRealHoje <= 0) continue;

                precosAtuais[custodia.Ticker] = precoRealHoje;

                if (custodia.PrecoMedio > 10000 || custodia.PrecoMedio <= 0)
                {
                    custodia.PrecoMedio = precoRealHoje;
                    await _custodiaRepo.AtualizarCustodiaAsync(new Custodia { ContaGraficaId = contaFilhote.Id, Ticker = custodia.Ticker, Quantidade = 0, PrecoMedio = precoRealHoje, DataUltimaAtualizacao = DateTime.Now });
                }

                patrimonioReal += custodia.Quantidade * precoRealHoje;
            }

            if (patrimonioReal <= 0) return;

            var estrategiaAlvo = new List<DemandaCesta>();
            if (cliente.TipoCesta == "PERSONALIZADA")
            {
                var itensVip = await _clienteRepo.ObterCestaVipAsync(cliente.Id);
                if (itensVip != null) foreach (var item in itensVip) estrategiaAlvo.Add(new DemandaCesta { Ticker = item.Ticker, Percentual = item.Percentual / 100m });
            }
            else
            {
                var cestaGlobal = await _obterCestaAtualQuery.ExecutarAsync();
                if (cestaGlobal != null) foreach (var item in cestaGlobal.Itens) estrategiaAlvo.Add(new DemandaCesta { Ticker = item.Ticker, Percentual = item.Percentual });
            }

            var tickersAlvo = estrategiaAlvo.Select(e => e.Ticker).ToList();

            // 3.1 Vender ativos Órfãos (O dinheiro ENTRA no caixa)
            var ativosOrfaos = custodiasDb.Where(c => !tickersAlvo.Contains(c.Ticker) && c.Quantidade > 0);
            foreach (var orfao in ativosOrfaos)
            {
                var precoHoje = precosAtuais.ContainsKey(orfao.Ticker) ? precosAtuais[orfao.Ticker] : _cotacaoService.ObterPrecoFechamento("cotacoes", orfao.Ticker);
                
                saldoCaixa += (orfao.Quantidade * precoHoje); // Injeta a venda no caixa!
                
                var id = await _custodiaRepo.AtualizarCustodiaAsync(new Custodia { ContaGraficaId = contaFilhote.Id, Ticker = orfao.Ticker, Quantidade = -orfao.Quantidade, PrecoMedio = orfao.PrecoMedio, DataUltimaAtualizacao = DateTime.Now });
                await _ordemRepo.RegistrarDistribuicaoAsync(new Distribuicao { OrdemCompraId = 0, CustodiaFilhoteId = id, Ticker = orfao.Ticker, Quantidade = -orfao.Quantidade, PrecoUnitario = precoHoje, DataDistribuicao = DateTime.Now });
            }

            // 3.2 Ajustar os ativos da estratégia (Comprar e Vender)
            foreach (var alvo in estrategiaAlvo)
            {
                var precoHoje = precosAtuais.ContainsKey(alvo.Ticker) ? precosAtuais[alvo.Ticker] : _cotacaoService.ObterPrecoFechamento("cotacoes", alvo.Ticker);
                if (precoHoje <= 0) continue;

                var custodiaAtual = custodiasDb.FirstOrDefault(c => c.Ticker == alvo.Ticker);
                int qtdAtual = custodiaAtual?.Quantidade ?? 0;

                decimal valorAlvoEsperado = patrimonioReal * alvo.Percentual;
                int qtdAlvoEsperada = (int)Math.Floor(valorAlvoEsperado / precoHoje);
                int diferenca = qtdAlvoEsperada - qtdAtual;

                if (diferenca < 0) // VENDER O EXCESSO (Dinheiro ENTRA no caixa)
                {
                    int qtdVender = Math.Abs(diferenca);
                    saldoCaixa += (qtdVender * precoHoje); 

                    var id = await _custodiaRepo.AtualizarCustodiaAsync(new Custodia { ContaGraficaId = contaFilhote.Id, Ticker = alvo.Ticker, Quantidade = -qtdVender, PrecoMedio = custodiaAtual.PrecoMedio, DataUltimaAtualizacao = DateTime.Now });
                    await _ordemRepo.RegistrarDistribuicaoAsync(new Distribuicao { OrdemCompraId = 0, CustodiaFilhoteId = id, Ticker = alvo.Ticker, Quantidade = -qtdVender, PrecoUnitario = precoHoje, DataDistribuicao = DateTime.Now });
                }
            }

            foreach (var alvo in estrategiaAlvo)
            {
                var precoHoje = precosAtuais.ContainsKey(alvo.Ticker) ? precosAtuais[alvo.Ticker] : 0;
                if (precoHoje <= 0) continue;

                var custodiaAtual = custodiasDb.FirstOrDefault(c => c.Ticker == alvo.Ticker);
                int qtdAtual = custodiaAtual?.Quantidade ?? 0;

                decimal valorAlvoEsperado = patrimonioReal * alvo.Percentual;
                int qtdAlvoEsperada = (int)Math.Floor(valorAlvoEsperado / precoHoje);
                int diferenca = qtdAlvoEsperada - qtdAtual;

                if (diferenca > 0) // COMPRAR A FALTA (Dinheiro SAI do caixa)
                {
                    // Trava de segurança: Só compra se tiver dinheiro no caixa!
                    decimal custo = diferenca * precoHoje;
                    if (custo > saldoCaixa)
                    {
                        diferenca = (int)Math.Floor(saldoCaixa / precoHoje);
                        custo = diferenca * precoHoje;
                    }

                    if (diferenca > 0)
                    {
                        saldoCaixa -= custo;

                        var id = await _custodiaRepo.AtualizarCustodiaAsync(new Custodia { ContaGraficaId = contaFilhote.Id, Ticker = alvo.Ticker, Quantidade = diferenca, PrecoMedio = precoHoje, DataUltimaAtualizacao = DateTime.Now });
                        await _ordemRepo.RegistrarDistribuicaoAsync(new Distribuicao { OrdemCompraId = 0, CustodiaFilhoteId = id, Ticker = alvo.Ticker, Quantidade = diferenca, PrecoUnitario = precoHoje, DataDistribuicao = DateTime.Now });
                    }
                }
            }

            // Atualiza o saldo final do cliente no banco de dados!
            await _clienteRepo.AtualizarSaldoContaCorrenteAsync(clienteId, saldoCaixa);
        }
    }

    public class DemandaCesta
    {
        public Cliente Cliente { get; set; }
        public string Ticker { get; set; }
        public decimal Percentual { get; set; }
    }
}