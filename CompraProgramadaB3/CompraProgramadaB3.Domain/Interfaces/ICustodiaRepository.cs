using CompraProgramadaB3.Domain.Entidades;

namespace CompraProgramadaB3.Domain.Interfaces
{
    public interface ICustodiaRepository
    {
        Task<IEnumerable<Custodia>> ObterResiduosMasterAsync(long contaMasterId);
        Task<IEnumerable<Custodia>> ObterCustodiaFilhoteAsync(long contaGraficaFilhoteId);
        Task<long> AtualizarCustodiaAsync(Custodia custodia);
    }
}