using Dapper;
using MySqlConnector;
using Microsoft.Extensions.Configuration;
using CompraProgramadaB3.Domain.Interfaces;
using CompraProgramadaB3.Domain.Entidades; 

namespace CompraProgramadaB3.Infrastructure.Repositories
{
    public class AtivoB3Repository : IAtivoB3Repository
    {
        private readonly string _connectionString;

        public AtivoB3Repository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task SincronizarAtivosAsync(IEnumerable<string> tickers, DateTime dataPregao)
        {
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // 1. Marca todos como Inativos (0) inicialmente. 
                // Quem não vier no arquivo de hoje, vai continuar Inativo (saiu da bolsa).
                var sqlInativar = "UPDATE AtivosDisponiveis SET Ativo = 0";
                await connection.ExecuteAsync(sqlInativar, transaction: transaction);

                // 2. Faz o UPSERT dos tickers que vieram no arquivo
                var sqlUpsert = @"
                    INSERT INTO AtivosDisponiveis (Ticker, NomePregao, Ativo, DataUltimaAtualizacao) 
                    VALUES (@Ticker, 'B3', 1, @DataAtualizacao)
                    ON DUPLICATE KEY UPDATE 
                    Ativo = 1, DataUltimaAtualizacao = @DataAtualizacao;";

                // Monta a lista de objetos anônimos para o Dapper rodar em lote (Batch)
                var parametros = tickers.Select(t => new
                {
                    Ticker = t,
                    DataAtualizacao = dataPregao
                });

                await connection.ExecuteAsync(sqlUpsert, parametros, transaction: transaction);

                // Comita a transação se tudo deu certo
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // --- NOVO MÉTODO PARA ALIMENTAR O FRONT-END ---
        public async Task<IEnumerable<AtivoDisponivel>> ObterTodosAtivosAsync()
        {
            using var connection = new MySqlConnection(_connectionString);

            // Buscamos apenas os ativos válidos (Ativo = 1) para o Gestor não escolher ação morta
            var query = @"SELECT Id, Ticker, NomePregao, DataUltimaAtualizacao as DataAtualizacao 
                          FROM AtivosDisponiveis 
                          WHERE Ativo = 1 
                          ORDER BY Ticker ASC;";

            return await connection.QueryAsync<AtivoDisponivel>(query);
        }
    }
}