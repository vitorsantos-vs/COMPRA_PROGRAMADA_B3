using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Application.Commands
{
    // 1. O Contrato
    public interface IAtualizarCestaCommand
    {
        Task<bool> ExecutarAsync(NovaCestaRequest request);
    }

    // 2. Os DTOs de Entrada (O que o Angular vai mandar para o C#)
    public class NovaCestaRequest
    {
        public string Nome { get; set; } = string.Empty;
        public List<NovoItemCestaRequest> Itens { get; set; } = new();
    }

    public class NovoItemCestaRequest
    {
        public string Ticker { get; set; } = string.Empty;
        public decimal Percentual { get; set; }
    }

    // 3. A Implementação do Command com Transação Segura
    public class AtualizarCestaCommand : IAtualizarCestaCommand
    {
        private readonly string _connectionString;

        public AtualizarCestaCommand(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<bool> ExecutarAsync(NovaCestaRequest request)
        {
            // ALTERADO: Validação de negócio agora espera 100m (100%) enviado pelo Angular
            var soma = request.Itens.Sum(i => i.Percentual);
            if (soma != 100m)
                throw new Exception($"ERRO DETECTADO: A soma dos percentuais deve ser exatamente 100%. Atual: {soma}%");

            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            // Inicia a transação de banco de dados
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Invalida a cesta antiga
                var desativarQuery = "UPDATE CestasRecomendacao SET Ativa = 0 WHERE Ativa = 1;";
                await connection.ExecuteAsync(desativarQuery, transaction: transaction);

                // 2. Insere a nova cesta e pega o ID gerado
                var insertCestaQuery = @"INSERT INTO CestasRecomendacao (Nome, DataCriacao, Ativa) 
                                         VALUES (@Nome, @DataCriacao, 1);
                                         SELECT LAST_INSERT_ID();";

                var novaCestaId = await connection.ExecuteScalarAsync<long>(insertCestaQuery,
                    new { Nome = request.Nome, DataCriacao = DateTime.Now }, transaction);

                // 3. Insere os novos tickers associados à nova cesta
                var insertItemQuery = @"INSERT INTO ItensCesta (CestaId, Ticker, Percentual) 
                                        VALUES (@CestaId, @Ticker, @Percentual);";

                foreach (var item in request.Itens)
                {
                    // ALTERADO: Converte de volta para decimal (ex: 60 vira 0.60) para não quebrar o cálculo do Motor
                    decimal percDecimal = item.Percentual / 100m;

                    await connection.ExecuteAsync(insertItemQuery,
                        new { CestaId = novaCestaId, Ticker = item.Ticker, Percentual = percDecimal }, transaction);
                }

                // Se chegou até aqui sem quebrar, consolida no banco!
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                // Se der qualquer erro (ex: banco caiu), desfaz tudo!
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}