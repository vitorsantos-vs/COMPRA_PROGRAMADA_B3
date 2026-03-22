using System.Data;
using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Infrastructure.Repositorios
{
    public class CustodiaRepository : ICustodiaRepository
    {
        private readonly string _connectionString;

        public CustodiaRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<IEnumerable<Custodia>> ObterResiduosMasterAsync(long contaMasterId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = "SELECT * FROM Custodias WHERE ContaGraficaId = @ContaMasterId AND Quantidade > 0;";
            return await connection.QueryAsync<Custodia>(query, new { ContaMasterId = contaMasterId });
        }

        public async Task<IEnumerable<Custodia>> ObterCustodiaFilhoteAsync(long contaGraficaFilhoteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = "SELECT * FROM Custodias WHERE ContaGraficaId = @ContaGraficaId;";
            return await connection.QueryAsync<Custodia>(query, new { ContaGraficaId = contaGraficaFilhoteId });
        }

        public async Task<long> AtualizarCustodiaAsync(Custodia custodia)
        {
            using var connection = new MySqlConnection(_connectionString);

            // Busca se o cliente já tem essa ação na carteira
            var checkQuery = "SELECT Id, Quantidade, PrecoMedio FROM Custodias WHERE ContaGraficaId = @ContaGraficaId AND Ticker = @Ticker;";
            var custodiaExistente = await connection.QueryFirstOrDefaultAsync<Custodia>(checkQuery, custodia);

            if (custodiaExistente != null)
            {
                // INTELIGÊNCIA B3: Cálculo do Preço Médio Ponderado com Proteção Matemática
                var valorTotalAntigo = custodiaExistente.Quantidade * custodiaExistente.PrecoMedio;
                var valorTotalNovo = custodia.Quantidade * custodia.PrecoMedio;

                var novaQuantidadeTotal = custodiaExistente.Quantidade + custodia.Quantidade;
                decimal novoPrecoMedio = 0;

                // Proteção contra Divisão por Zero (ex: quando a Master zera a posição)
                if (novaQuantidadeTotal > 0)
                {
                    novoPrecoMedio = (valorTotalAntigo + valorTotalNovo) / novaQuantidadeTotal;
                }
                else
                {
                    novoPrecoMedio = custodiaExistente.PrecoMedio;
                }

                var updateQuery = @"UPDATE Custodias 
                                    SET Quantidade = @NovaQuantidade, 
                                        PrecoMedio = @NovoPrecoMedio, 
                                        DataUltimaAtualizacao = @DataUltimaAtualizacao 
                                    WHERE Id = @Id;";

                await connection.ExecuteAsync(updateQuery, new
                {
                    NovaQuantidade = novaQuantidadeTotal,
                    NovoPrecoMedio = Math.Round(novoPrecoMedio, 4), // Mercado financeiro usa 4 casas
                    DataUltimaAtualizacao = custodia.DataUltimaAtualizacao,
                    Id = custodiaExistente.Id
                });

                return custodiaExistente.Id;
            }
            else
            {
                // Se for a primeira compra dessa ação, insere normal
                var insertQuery = @"INSERT INTO Custodias (ContaGraficaId, Ticker, Quantidade, PrecoMedio, DataUltimaAtualizacao) 
                                    VALUES (@ContaGraficaId, @Ticker, @Quantidade, @PrecoMedio, @DataUltimaAtualizacao);
                                    SELECT LAST_INSERT_ID();";
                return await connection.ExecuteScalarAsync<long>(insertQuery, custodia);
            }
        }
    }
}