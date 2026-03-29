using System;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Application.Servicos
{
    public interface IMotorCompraService
    {
        Task ExecutarCompraProgramadaAsync(DateTime dataReferencia);
        Task RebalancearCarteiraAsync(long clienteId); // ADICIONE ESTA LINHA
    }
}