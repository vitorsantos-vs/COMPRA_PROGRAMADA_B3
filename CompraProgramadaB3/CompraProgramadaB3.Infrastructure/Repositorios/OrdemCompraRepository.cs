using System.Data;
using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Infrastructure.Repositorios
{
    public class OrdemCompraRepository : IOrdemCompraRepository
    {
        private readonly string _connectionString;

        public OrdemCompraRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<long> RegistrarOrdemCompraAsync(OrdemCompra ordem)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = @"INSERT INTO OrdensCompra 
                          (ContaMasterId, Ticker, Quantidade, PrecoUnitario, TipoMercado, DataExecucao) 
                          VALUES (@ContaMasterId, @Ticker, @Quantidade, @PrecoUnitario, @TipoMercado, @DataExecucao);
                          SELECT LAST_INSERT_ID();";

            return await connection.ExecuteScalarAsync<long>(query, ordem);
        }

        public async Task RegistrarDistribuicaoAsync(Distribuicao distribuicao)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = @"INSERT INTO Distribuicoes 
                          (OrdemCompraId, CustodiaFilhoteId, Ticker, Quantidade, PrecoUnitario, DataDistribuicao) 
                          VALUES (@OrdemCompraId, @CustodiaFilhoteId, @Ticker, @Quantidade, @PrecoUnitario, @DataDistribuicao);";
            await connection.ExecuteAsync(query, distribuicao);
        }
    }
}