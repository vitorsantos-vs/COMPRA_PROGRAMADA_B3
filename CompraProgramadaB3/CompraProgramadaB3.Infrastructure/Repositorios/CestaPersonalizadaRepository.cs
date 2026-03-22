using Dapper;
using MySqlConnector;
using Microsoft.Extensions.Configuration;
using System.Linq;
using System.Threading.Tasks;
using CompraProgramadaB3.Domain.Entidades;
using CompraProgramadaB3.Domain.Interfaces;

namespace CompraProgramadaB3.Infrastructure.Repositories
{
    public class CestaPersonalizadaRepository : ICestaPersonalizadaRepository
    {
        private readonly string _connectionString;

        public CestaPersonalizadaRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<CestaPersonalizada> ObterCestaPorClienteAsync(long clienteId)
        {
            using var conn = new MySqlConnection(_connectionString);

            // 1. Busca o cabeçalho da cesta
            var sqlCesta = "SELECT * FROM CestasPersonalizadas WHERE ClienteId = @ClienteId";
            var cesta = await conn.QueryFirstOrDefaultAsync<CestaPersonalizada>(sqlCesta, new { ClienteId = clienteId });

            if (cesta != null)
            {
                // 2. Busca os itens (PETR4, VALE3, etc) e os seus percentuais
                var sqlItens = "SELECT Ticker, Percentual FROM ItensCestaPersonalizada WHERE CestaPersonalizadaId = @CestaId";
                var itens = await conn.QueryAsync<ItemCestaPersonalizada>(sqlItens, new { CestaId = cesta.Id });
                cesta.Itens = itens.ToList();
            }

            return cesta;
        }
    }
}