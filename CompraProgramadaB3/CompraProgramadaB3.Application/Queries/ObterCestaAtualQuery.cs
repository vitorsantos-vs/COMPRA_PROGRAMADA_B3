using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Application.Queries
{
    // 1. O Contrato
    public interface IObterCestaAtualQuery
    {
        Task<CestaRecomendacaoDTO> ExecutarAsync();
    }

    // 2. Os DTOs (Data Transfer Objects) moldados para a tela do Angular
    public class CestaRecomendacaoDTO
    {
        public long CestaId { get; set; }
        // ADICIONADO: O Angular precisa do Nome para mostrar na vitrine
        public string Nome { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public List<ItemCestaDTO> Itens { get; set; } = new();
    }

    public class ItemCestaDTO
    {
        public string Ticker { get; set; } = string.Empty;
        public decimal Percentual { get; set; }
    }

    // 3. A Implementação Dapper de Alta Performance
    public class ObterCestaAtualQuery : IObterCestaAtualQuery
    {
        private readonly string _connectionString;

        public ObterCestaAtualQuery(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public async Task<CestaRecomendacaoDTO> ExecutarAsync()
        {
            using var connection = new MySqlConnection(_connectionString);

            // ALTERADO: Agora busca o Nome também na query
            var cestaQuery = "SELECT Id as CestaId, Nome, DataCriacao FROM CestasRecomendacao WHERE Ativa = 1 LIMIT 1;";
            var cesta = await connection.QueryFirstOrDefaultAsync<CestaRecomendacaoDTO>(cestaQuery);

            if (cesta != null)
            {
                // Busca os ativos atrelados a ela
                var itensQuery = "SELECT Ticker, Percentual FROM ItensCesta WHERE CestaId = @CestaId;";
                var itens = await connection.QueryAsync<ItemCestaDTO>(itensQuery, new { CestaId = cesta.CestaId });
                cesta.Itens = itens.ToList();
            }

            return cesta ?? new CestaRecomendacaoDTO();
        }
    }
}