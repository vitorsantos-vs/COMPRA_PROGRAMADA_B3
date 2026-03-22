using System.Threading.Tasks;
using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface ICestaPersonalizadaRepository
    {
        Task<CestaPersonalizada> ObterCestaPorClienteAsync(long clienteId);
    }
}