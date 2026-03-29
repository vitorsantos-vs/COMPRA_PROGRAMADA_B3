using System.Collections.Generic;
using System.Threading.Tasks;
using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Infrastructure.Repositorios
{
    public class ClienteRepository : IClienteRepository
    {
        private readonly string _connectionString;

        public ClienteRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<IEnumerable<Cliente>> ObterClientesAtivosAsync()
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryAsync<Cliente>("SELECT * FROM Clientes WHERE Ativo = 1;");
        }

        public async Task<ContaGrafica> ObterContaMasterAsync()
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ContaGrafica>("SELECT * FROM ContasGraficas WHERE Tipo = 'MASTER';");
        }

        public async Task<ContaGrafica> ObterContaFilhoteAsync(long clienteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ContaGrafica>("SELECT * FROM ContasGraficas WHERE ClienteId = @ClienteId AND Tipo = 'FILHOTE';", new { ClienteId = clienteId });
        }

        public async Task<long> CadastrarClienteAsync(Cliente cliente)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = @"INSERT INTO Clientes (Nome, CPF, Email, ValorMensal, Ativo, DataAdesao, TipoCesta) 
                          VALUES (@Nome, @CPF, @Email, @ValorMensal, 1, NOW(), @TipoCesta);
                          SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<long>(query, cliente);
        }

        public async Task CriarContaGraficaAsync(long clienteId, string numeroConta, string tipo)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = @"INSERT INTO ContasGraficas (ClienteId, Tipo) 
                          VALUES (@ClienteId, @Tipo);";
            await connection.ExecuteAsync(query, new { ClienteId = clienteId, Tipo = tipo });
        }

        public async Task<IEnumerable<Cliente>> ObterClientesPersonalizadosAsync()
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"
                SELECT Id, Nome, CPF, ValorMensal 
                FROM Clientes 
                WHERE TipoCesta = 'PERSONALIZADA' AND Ativo = 1;";

            return await connection.QueryAsync<Cliente>(sql);
        }

        public async Task SalvarCestaVipAsync(long clienteId, IEnumerable<ItemCestaPersonalizada> itens)
        {
            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                var sqlBusca = "SELECT Id FROM CestasPersonalizadas WHERE ClienteId = @ClienteId";
                var cestaId = await connection.QueryFirstOrDefaultAsync<long?>(sqlBusca, new { ClienteId = clienteId }, transaction);

                if (!cestaId.HasValue)
                {
                    var sqlInsertCesta = "INSERT INTO CestasPersonalizadas (ClienteId, DataCriacao) VALUES (@ClienteId, NOW()); SELECT LAST_INSERT_ID();";
                    cestaId = await connection.ExecuteScalarAsync<long>(sqlInsertCesta, new { ClienteId = clienteId }, transaction);
                }
                else
                {
                    var sqlDelete = "DELETE FROM ItensCestaPersonalizada WHERE CestaPersonalizadaId = @CestaId";
                    await connection.ExecuteAsync(sqlDelete, new { CestaId = cestaId.Value }, transaction);
                }

                var sqlInsertItem = "INSERT INTO ItensCestaPersonalizada (CestaPersonalizadaId, Ticker, Percentual) VALUES (@CestaId, @Ticker, @Percentual)";

                foreach (var item in itens)
                {
                    decimal percDecimal = item.Percentual / 100m;
                    await connection.ExecuteAsync(sqlInsertItem, new { CestaId = cestaId.Value, Ticker = item.Ticker, Percentual = percDecimal }, transaction);
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IEnumerable<ItemCestaPersonalizada>> ObterCestaVipAsync(long clienteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var sql = @"
                SELECT i.Ticker, (i.Percentual * 100) as Percentual 
                FROM CestasPersonalizadas c
                INNER JOIN ItensCestaPersonalizada i ON c.Id = i.CestaPersonalizadaId
                WHERE c.ClienteId = @ClienteId;";

            return await connection.QueryAsync<ItemCestaPersonalizada>(sql, new { ClienteId = clienteId });
        }

        // ==========================================
        // --- NOVOS MÉTODOS DE AUTENTICAÇÃO ---
        // ==========================================

        public async Task CadastrarLoginAsync(string cpf, string senhaHash, string perfil, long? clienteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = @"INSERT INTO UsuariosLogin (Cpf, SenhaHash, Perfil, ClienteId) 
                          VALUES (@Cpf, @SenhaHash, @Perfil, @ClienteId);";
            await connection.ExecuteAsync(query, new { Cpf = cpf, SenhaHash = senhaHash, Perfil = perfil, ClienteId = clienteId });
        }

        public async Task<UsuarioLogin> ObterLoginPorCpfAsync(string cpf)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = "SELECT * FROM UsuariosLogin WHERE Cpf = @Cpf LIMIT 1;";
            return await connection.QueryFirstOrDefaultAsync<UsuarioLogin>(query, new { Cpf = cpf });
        }

        // ==========================================
        // --- NOVOS MÉTODOS DE CONTA CORRENTE ---
        // ==========================================

        public async Task<ContaCorrente> ObterContaCorrenteAsync(long clienteId)
        {
            using var connection = new MySqlConnection(_connectionString);
            var query = "SELECT * FROM ContasCorrentes WHERE ClienteId = @ClienteId LIMIT 1;";
            return await connection.QueryFirstOrDefaultAsync<ContaCorrente>(query, new { ClienteId = clienteId });
        }

        public async Task AtualizarSaldoContaCorrenteAsync(long clienteId, decimal novoSaldo)
        {
            using var connection = new MySqlConnection(_connectionString);

            // UPSERT INTELIGENTE: Se a conta não existir, ele faz o INSERT. Se já existir (pela restrição UNIQUE do ClienteId), faz o UPDATE!
            var query = @"
                INSERT INTO ContasCorrentes (ClienteId, Saldo, DataUltimaAtualizacao) 
                VALUES (@ClienteId, @Saldo, NOW()) 
                ON DUPLICATE KEY UPDATE 
                Saldo = @Saldo, DataUltimaAtualizacao = NOW();";

            await connection.ExecuteAsync(query, new { ClienteId = clienteId, Saldo = novoSaldo });
        }
    }
}