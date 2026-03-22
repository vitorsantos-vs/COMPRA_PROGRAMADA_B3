using Dapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace CompraProgramadaB3.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SetupController : ControllerBase
    {
        private readonly string _connectionString;

        public SetupController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        [HttpPost("preparar-ambiente-teste")]
        public async Task<IActionResult> PrepararAmbiente()
        {
            using var connection = new MySqlConnection(_connectionString);

            var sqlCorretora = @"INSERT IGNORE INTO Clientes (Nome, CPF, Email, ValorMensal, Ativo, DataAdesao) 
                                 VALUES ('Itaú Corretora', '00000000000', 'master@itau.com.br', 0, 1, NOW());
                                 SELECT Id FROM Clientes WHERE CPF = '00000000000';";
            var corretoraId = await connection.ExecuteScalarAsync<long>(sqlCorretora);

            if (corretoraId > 0)
            {
                var sqlMaster = @"INSERT IGNORE INTO ContasGraficas (ClienteId, NumeroConta, Tipo, DataCriacao) 
                                  VALUES (@ClienteId, 'MASTER-001', 'MASTER', NOW());";
                await connection.ExecuteAsync(sqlMaster, new { ClienteId = corretoraId });
            }

            var sqlCliente = @"INSERT IGNORE INTO Clientes (Nome, CPF, Email, ValorMensal, Ativo, DataAdesao) 
                               VALUES ('Cliente Teste', '11122233344', 'teste@itau.com.br', 3000.00, 1, NOW());
                               SELECT Id FROM Clientes WHERE CPF = '11122233344';";
            var clienteId = await connection.ExecuteScalarAsync<long>(sqlCliente);

            if (clienteId > 0)
            {
                var sqlFilhote = @"INSERT IGNORE INTO ContasGraficas (ClienteId, NumeroConta, Tipo, DataCriacao) 
                                   VALUES (@ClienteId, 'FILHOTE-001', 'FILHOTE', NOW());";
                await connection.ExecuteAsync(sqlFilhote, new { ClienteId = clienteId });
            }

            return Ok("Ambiente preparado! A Conta Master, a Corretora e o Cliente Teste foram criados com sucesso absoluto.");
        }
    }
}