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
            // --- NOVA VALIDAÇÃO: AJUSTE DE FIM DE SEMANA ---
            if (dataReferencia.DayOfWeek == DayOfWeek.Saturday)
            {
                Console.WriteLine($"\n[CALENDÁRIO B3] O dia {dataReferencia:dd/MM/yyyy} é Sábado. Ajustando compra para Segunda-feira (+2 dias).");
                dataReferencia = dataReferencia.AddDays(2);
            }
            else if (dataReferencia.DayOfWeek == DayOfWeek.Sunday)
            {
                Console.WriteLine($"\n[CALENDÁRIO B3] O dia {dataReferencia:dd/MM/yyyy} é Domingo. Ajustando compra para Segunda-feira (+1 dia).");
                dataReferencia = dataReferencia.AddDays(1);
            }

            var clientes = await _clienteRepo.ObterClientesAtivosAsync();
            if (!clientes.Any()) throw new Exception("ERRO DETECTADO: Nenhum cliente ativo!");

            var contaMaster = await _clienteRepo.ObterContaMasterAsync();
            if (contaMaster == null) throw new Exception("ERRO DETECTADO: Conta MASTER não encontrada!");

            var cestaGlobalAtiva = await _obterCestaAtualQuery.ExecutarAsync();
            bool temCestaGlobal = cestaGlobalAtiva != null && cestaGlobalAtiva.Itens.Any();

            var demandasPorCliente = new List<DemandaCesta>();

            Console.WriteLine("\n=== [RAIO-X DO MOTOR] INICIANDO MAPEAMENTO ===");

            // --- PASSO 1: MAPEAMENTO DE DEMANDAS ---
            foreach (var c in clientes)
            {
                Console.WriteLine($"\n[RAIO-X] Analisando Cliente ID: {c.Id}");
                Console.WriteLine($"  -> Valor Mensal que chegou no C#: R$ {c.ValorMensal}");
                Console.WriteLine($"  -> Tipo de Cesta que chegou no C#: '{c.TipoCesta}'");

                if (c.ValorMensal <= 0)
                {
                    Console.WriteLine("  -> [PULOU] Cliente não tem saldo suficiente segundo o C#.");
                    continue;
                }

                if (c.TipoCesta == "PERSONALIZADA")
                {
                    Console.WriteLine("  -> Buscando cesta PERSONALIZADA no banco...");

                    var itensVip = await _clienteRepo.ObterCestaVipAsync(c.Id);

                    if (itensVip != null && itensVip.Any())
                    {
                        var listaItens = itensVip.ToList();
                        Console.WriteLine($"  -> SUCESSO: Cesta customizada encontrada com {listaItens.Count} ativos.");

                        foreach (var item in listaItens)
                        {
                            decimal percDecimal = item.Percentual / 100m;
                            Console.WriteLine($"       - Inserido na demanda: {item.Ticker} ({item.Percentual}%)");
                            demandasPorCliente.Add(new DemandaCesta { Cliente = c, Ticker = item.Ticker, Percentual = percDecimal });
                        }
                    }
                    else
                    {
                        Console.WriteLine($"  -> [FALHA] Cliente é PERSONALIZADA, mas a tabela 'ItensCestaPersonalizada' retornou vazia ou nula para ele.");
                    }
                }
                else
                {
                    Console.WriteLine("  -> Usando Cesta PADRÃO do Gestor.");
                    if (temCestaGlobal)
                    {
                        foreach (var item in cestaGlobalAtiva.Itens)
                        {
                            demandasPorCliente.Add(new DemandaCesta { Cliente = c, Ticker = item.Ticker, Percentual = item.Percentual });
                        }
                    }
                }
            }

            Console.WriteLine("\n=== [RAIO-X DO MOTOR] CALCULANDO AS COTAS ===");

            if (!demandasPorCliente.Any())
            {
                Console.WriteLine("[ERRO FATAL] Nenhuma demanda de compra foi montada.");
                return;
            }

            bool comprouAlgo = false;
            var tickersAgrupados = demandasPorCliente.GroupBy(d => d.Ticker).ToList();

            // --- PASSO 2 E 3: AGRUPAMENTO E CÁLCULO ---
            foreach (var grupoTicker in tickersAgrupados)
            {
                var ticker = grupoTicker.Key;
                var precoFechamento = _cotacaoService.ObterPrecoFechamento("cotacoes", ticker);

                Console.WriteLine($"\n[RAIO-X Ticker] {ticker} | Preço B3: R$ {precoFechamento}");

                if (precoFechamento <= 0) continue;

                int qtdTotalComprar = 0;
                var mapQtdCliente = new Dictionary<long, int>();

                foreach (var demanda in grupoTicker)
                {
                    var valorParaOCliente = (demanda.Cliente.ValorMensal / 3) * demanda.Percentual;
                    var qtd = (int)Math.Floor(valorParaOCliente / precoFechamento);

                    Console.WriteLine($"  -> Cliente {demanda.Cliente.Id}: Direito a {qtd} cotas (Dinheiro separado: R$ {valorParaOCliente:F2})");

                    if (qtd > 0)
                    {
                        qtdTotalComprar += qtd;
                        mapQtdCliente[demanda.Cliente.Id] = qtd;
                    }
                }

                if (qtdTotalComprar <= 0) continue;

                long primeiraOrdemId = 0;
                Console.WriteLine($"  -> [AÇÃO B3] Vamos comprar um total de {qtdTotalComprar} cotas de {ticker}.");

                // --- INTELIGÊNCIA B3: DESCONTO DA CUSTÓDIA MASTER ---
                var residuosMaster = await _custodiaRepo.ObterResiduosMasterAsync(contaMaster.Id);
                var residuoDesteTicker = residuosMaster.FirstOrDefault(c => c.Ticker == ticker && c.Quantidade > 0);

                int qtdAproveitadaDaMaster = 0;
                if (residuoDesteTicker != null)
                {
                    qtdAproveitadaDaMaster = Math.Min(qtdTotalComprar, residuoDesteTicker.Quantidade);
                    qtdTotalComprar -= qtdAproveitadaDaMaster;

                    var custodiaMasterUpdate = new Custodia
                    {
                        ContaGraficaId = contaMaster.Id,
                        Ticker = ticker,
                        Quantidade = -qtdAproveitadaDaMaster,
                        PrecoMedio = precoFechamento,
                        DataUltimaAtualizacao = dataReferencia
                    };
                    await _custodiaRepo.AtualizarCustodiaAsync(custodiaMasterUpdate);
                    comprouAlgo = true;
                    Console.WriteLine($"  -> [RESÍDUO] Aproveitamos {qtdAproveitadaDaMaster} cotas da Master.");
                }

                // --- INTELIGÊNCIA B3: DIVISÃO DE LOTES B3 ---
                if (qtdTotalComprar > 0)
                {
                    int qtdLote = (qtdTotalComprar / 100) * 100;
                    int qtdFracionario = qtdTotalComprar % 100;

                    if (qtdLote > 0)
                    {
                        var ordemLote = new OrdemCompra
                        {
                            ContaMasterId = contaMaster.Id,
                            Ticker = ticker,
                            Quantidade = qtdLote,
                            PrecoUnitario = precoFechamento,
                            TipoMercado = "LOTE",
                            DataExecucao = dataReferencia
                        };
                        primeiraOrdemId = await _ordemRepo.RegistrarOrdemCompraAsync(ordemLote);
                        comprouAlgo = true;
                    }

                    if (qtdFracionario > 0)
                    {
                        var ordemFrac = new OrdemCompra
                        {
                            ContaMasterId = contaMaster.Id,
                            Ticker = ticker + "F",
                            Quantidade = qtdFracionario,
                            PrecoUnitario = precoFechamento,
                            TipoMercado = "FRACIONARIO",
                            DataExecucao = dataReferencia
                        };
                        var idFrac = await _ordemRepo.RegistrarOrdemCompraAsync(ordemFrac);
                        if (primeiraOrdemId == 0) primeiraOrdemId = idFrac;
                        comprouAlgo = true;
                    }
                }

                // --- PASSO 4: DISTRIBUIÇÃO ---
                foreach (var demanda in grupoTicker)
                {
                    if (!mapQtdCliente.TryGetValue(demanda.Cliente.Id, out int qtdParaOCliente)) continue;

                    var contaFilhote = await _clienteRepo.ObterContaFilhoteAsync(demanda.Cliente.Id);
                    if (contaFilhote == null) continue;

                    var custodia = new Custodia
                    {
                        ContaGraficaId = contaFilhote.Id,
                        Ticker = ticker,
                        Quantidade = qtdParaOCliente,
                        PrecoMedio = precoFechamento,
                        DataUltimaAtualizacao = dataReferencia
                    };
                    var custodiaId = await _custodiaRepo.AtualizarCustodiaAsync(custodia);

                    if (primeiraOrdemId > 0)
                    {
                        var distribuicao = new Distribuicao
                        {
                            OrdemCompraId = primeiraOrdemId,
                            CustodiaFilhoteId = custodiaId,
                            Ticker = ticker,
                            Quantidade = qtdParaOCliente,
                            PrecoUnitario = precoFechamento,
                            DataDistribuicao = dataReferencia
                        };
                        await _ordemRepo.RegistrarDistribuicaoAsync(distribuicao);
                    }

                    var valorOperacao = qtdParaOCliente * precoFechamento;
                    var eventoIr = new EventoIR
                    {
                        ClienteId = demanda.Cliente.Id,
                        Tipo = "DEDO_DURO",
                        ValorBase = valorOperacao,
                        ValorIR = Math.Round(valorOperacao * 0.00005m, 2),
                        DataEvento = dataReferencia
                    };
                    try { await _mensageriaService.PublicarEventoIrAsync(eventoIr); } catch { }
                }
            }

            if (!comprouAlgo)
            {
                Console.WriteLine("\n[AVISO] Motor rodou, mas nenhum cliente teve cálculos que gerassem compra.");
            }
            Console.WriteLine("=== [RAIO-X DO MOTOR] FINALIZADO ===\n");
            return;
        }
    }

    public class DemandaCesta
    {
        public Cliente Cliente { get; set; }
        public string Ticker { get; set; }
        public decimal Percentual { get; set; }
    }
}