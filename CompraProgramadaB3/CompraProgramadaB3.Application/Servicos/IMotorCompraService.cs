namespace CompraProgramadaB3.Application.Servicos
{
    public interface IMotorCompraService
    {
        Task ExecutarCompraProgramadaAsync(DateTime dataReferencia);
    }
}