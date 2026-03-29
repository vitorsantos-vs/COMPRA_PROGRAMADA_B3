using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using CompraProgramadaB3.Domain.Interfaces;
using CompraProgramadaB3.Infrastructure.Repositorios;

namespace CompraProgramadaB3.Infrastructure.Integracoes
{
    public class CotahistParserService : ICotacaoB3Service
    {
        private readonly IAtivoB3Repository _ativoB3Repository;

        public CotahistParserService(IAtivoB3Repository ativoB3Repository)
        {
            _ativoB3Repository = ativoB3Repository;
        }

        // 1. MODO PRODUÇÃO RESILIENTE: Busca dinâmica + Regex para blindagem
        public decimal ObterPrecoFechamento(string nomeArquivo, string ticker)
        {
            try
            {
                var pastaCotacoes = Path.Combine(Directory.GetCurrentDirectory(), "cotacoes");
                if (!Directory.Exists(pastaCotacoes)) return 0;

                // Busca automática do arquivo mais novo (D+1, D+2)
                var arquivoMaisRecente = Directory.GetFiles(pastaCotacoes, "COTAHIST_D*.TXT")
                    .Where(f => Regex.IsMatch(Path.GetFileName(f), @"^COTAHIST_D\d{8}\.TXT$", RegexOptions.IgnoreCase))
                    .OrderByDescending(f => Path.GetFileName(f))
                    .FirstOrDefault();

                if (arquivoMaisRecente == null || !File.Exists(arquivoMaisRecente)) return 0;

                var linhas = File.ReadAllLines(arquivoMaisRecente);

                var linhaAtivo = linhas.FirstOrDefault(l =>
                    l.StartsWith("01") &&
                    l.Contains(ticker, StringComparison.OrdinalIgnoreCase));

                if (linhaAtivo == null) return 0;

                // PROGRAMAÇÃO DEFENSIVA: Captura os blocos de 13 dígitos independente dos espaços soltos!
                var match = Regex.Match(linhaAtivo, @"R\$\s*(\d{13})(\d{13})(\d{13})(\d{13})(\d{13})");

                if (!match.Success) return 0;

                // O Fechamento (PREULT) é o 5º bloco cravado
                var precoString = match.Groups[5].Value;

                if (decimal.TryParse(precoString, out decimal preco))
                {
                    return preco / 100m;
                }

                return 0;
            }
            catch
            {
                return 0;
            }
        }

        // 2. SINCRONIZAÇÃO DA BASE
        public async Task SincronizarBaseDeAtivosAsync()
        {
            var pastaCotacoes = Path.Combine(Directory.GetCurrentDirectory(), "cotacoes");
            if (!Directory.Exists(pastaCotacoes)) return;

            var arquivoMaisRecente = Directory.GetFiles(pastaCotacoes, "COTAHIST_D*.TXT")
                .Where(f => Regex.IsMatch(Path.GetFileName(f), @"^COTAHIST_D\d{8}\.TXT$", RegexOptions.IgnoreCase))
                .OrderByDescending(f => Path.GetFileName(f))
                .FirstOrDefault();

            if (arquivoMaisRecente == null || !File.Exists(arquivoMaisRecente)) return;

            var linhas = await File.ReadAllLinesAsync(arquivoMaisRecente);

            // A posição 12 do Ticker é a única que nunca muda, então o Substring aqui é seguro
            var tickersUnicos = linhas
                .Where(l => l.StartsWith("01"))
                .Select(l => l.Substring(12, 12).Trim())
                .Distinct()
                .ToList();

            if (tickersUnicos.Any())
            {
                await _ativoB3Repository.SincronizarAtivosAsync(tickersUnicos, DateTime.Now);
            }
        }
    }
}