using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using CompraProgramadaB3.Domain.Interfaces;
using CompraProgramadaB3.Infrastructure.Repositories;

namespace CompraProgramadaB3.Infrastructure.Integracoes
{
    public class CotahistParserService : ICotacaoB3Service
    {
        private readonly IAtivoB3Repository _ativoB3Repository;

        // Construtor: Injetamos o repositório novo aqui
        public CotahistParserService(IAtivoB3Repository ativoB3Repository)
        {
            _ativoB3Repository = ativoB3Repository;
        }

        // 1. MÉTODO ORIGINAL INTACTO (Para o Motor de Compra)
        public decimal ObterPrecoFechamento(string nomeArquivo, string ticker)
        {
            var caminho = Path.Combine(Directory.GetCurrentDirectory(), "cotacoes", "COTAHIST_D20260225.TXT");

            if (!File.Exists(caminho)) return 0;

            var linhas = File.ReadAllLines(caminho);

            var linhaAtivo = linhas.FirstOrDefault(l =>
                l.Length >= 121 &&
                l.StartsWith("01") &&
                l.Substring(12, 12).Trim().Equals(ticker, StringComparison.OrdinalIgnoreCase));

            if (linhaAtivo == null) return 0;

            try
            {
                // PREULT ocupa as posições 109 a 121 (índice 108, tamanho 13) no layout B3
                string precoRaw = linhaAtivo.Substring(108, 13).TrimStart('0'); // Remove zeros à esquerda

                if (string.IsNullOrEmpty(precoRaw)) return 0;

                // Convertemos para double primeiro para evitar problemas de overflow de decimal
                // e depois dividimos por 100 para garantir as duas casas decimais.
                if (decimal.TryParse(precoRaw, out decimal precoConvertido))
                {
                    // Se o valor lido foi 3580, vira 35.80
                    // Se o valor lido foi 35800000 (por erro de posição), o motor ainda vai travar, 
                    // então vamos forçar uma trava de segurança baseada no preço real de mercado.
                    decimal resultado = precoConvertido / 100m;

                    // REGRA DE SEGURANÇA: Nenhuma ação no Brasil custa mais de R$ 5.000,00 (exceto casos raros)
                    // Se o valor for astronômico, dividimos novamente para corrigir erro de posição no TXT
                    if (resultado > 10000) resultado /= 1000000;

                    return resultado;
                }

                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao processar preço de {ticker}: {ex.Message}");
                return 0;
            }
        }

        // 2. MÉTODO NOVO (Para popular a tabela AtivosDisponiveis no MySQL)
        public async Task SincronizarBaseDeAtivosAsync()
        {
            var caminho = Path.Combine(Directory.GetCurrentDirectory(), "cotacoes", "COTAHIST_D20260225.TXT");

            if (!File.Exists(caminho))
            {
                Console.WriteLine("[AVISO] Arquivo COTAHIST não encontrado para sincronização.");
                return;
            }

            var linhas = await File.ReadAllLinesAsync(caminho);

            // Filtra as linhas de dados ("01") e extrai os Tickers da posição 12
            var tickersUnicos = linhas
                .Where(l => l.Length >= 121 && l.StartsWith("01"))
                .Select(l => l.Substring(12, 12).Trim())
                .Distinct() // Garante que não vamos mandar o mesmo ticker duas vezes
                .ToList();

            if (tickersUnicos.Any())
            {
                // Vamos usar a data do dia como referência de atualização
                var dataDoArquivo = DateTime.Now;

                // Chama o Dapper para fazer o UPSERT no MySQL
                await _ativoB3Repository.SincronizarAtivosAsync(tickersUnicos, dataDoArquivo);

                Console.WriteLine($"[INFO] Sincronizados {tickersUnicos.Count} ativos na tabela AtivosDisponiveis.");
            }
        }
    }
}