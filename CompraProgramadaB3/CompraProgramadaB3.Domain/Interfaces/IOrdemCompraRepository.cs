using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface IOrdemCompraRepository
    {
        Task<long> RegistrarOrdemCompraAsync(OrdemCompra ordem);
        Task RegistrarDistribuicaoAsync(Distribuicao distribuicao);
    }
}