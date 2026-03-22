using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CompraProgramadaB3.Domain.Entidades; // Certifique-se de que a entidade AtivoDisponivel existe aqui

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface IAtivoB3Repository
    {
        Task SincronizarAtivosAsync(IEnumerable<string> tickers, DateTime dataPregao);
        Task<IEnumerable<AtivoDisponivel>> ObterTodosAtivosAsync();
    }
}