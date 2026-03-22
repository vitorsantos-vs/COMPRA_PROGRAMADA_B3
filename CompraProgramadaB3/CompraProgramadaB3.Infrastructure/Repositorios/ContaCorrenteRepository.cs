using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Infrastructure.Repositorios
{
    public class ContaCorrenteRepository : IContaCorrenteRepository
    {
        private readonly string _connectionString;

        public ContaCorrenteRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<ContaCorrente> ObterSaldoAsync(long clienteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = "SELECT * FROM ContaCorrente WHERE ClienteId = @ClienteId;";
            return await connection.QueryFirstOrDefaultAsync<ContaCorrente>(query, new { ClienteId = clienteId });
        }

        public async Task AtualizarSaldoAsync(long clienteId, decimal valorMovimentacao)
        {
            using var connection = new MySqlConnection(_connectionString);

            // Verifica se o cliente já tem conta corrente
            var saldoAtual = await ObterSaldoAsync(clienteId);

            if (saldoAtual != null)
            {
                // Se tem, apenas atualiza somando o valor (pode ser negativo para saques/compras)
                var updateQuery = @"UPDATE ContaCorrente 
                                    SET Saldo = Saldo + @ValorMovimentacao, DataUltimaAtualizacao = NOW() 
                                    WHERE ClienteId = @ClienteId;";
                await connection.ExecuteAsync(updateQuery, new { ValorMovimentacao = valorMovimentacao, ClienteId = clienteId });
            }
            else
            {
                // Se não tem, cria a conta corrente do zero com o valor inicial
                var insertQuery = @"INSERT INTO ContaCorrente (ClienteId, Saldo, DataUltimaAtualizacao) 
                                    VALUES (@ClienteId, @ValorMovimentacao, NOW());";
                await connection.ExecuteAsync(insertQuery, new { ClienteId = clienteId, ValorMovimentacao = valorMovimentacao });
            }
        }
    }
}