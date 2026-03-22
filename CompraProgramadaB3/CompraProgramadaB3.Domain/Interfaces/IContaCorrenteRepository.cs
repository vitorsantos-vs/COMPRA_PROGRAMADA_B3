using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface IContaCorrenteRepository
    {
        Task<ContaCorrente> ObterSaldoAsync(long clienteId);
        Task AtualizarSaldoAsync(long clienteId, decimal valorMovimentacao);
    }
}