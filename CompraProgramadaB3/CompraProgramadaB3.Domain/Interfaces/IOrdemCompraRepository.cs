using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface IOrdemCompraRepository
    {
        Task<long> RegistrarOrdemCompraAsync(OrdemCompra ordem);
        Task RegistrarDistribuicaoAsync(Distribuicao distribuicao);
        Task<IEnumerable<OperacaoVenda>> ObterVendasMensaisAsync(long clienteId, int ano, int mes);
    }
}