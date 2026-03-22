using CompraProgramadaB3.Application.Servicos;
using Quartz;

namespace CompraProgramadaB3.Application.Jobs
{
    public class CompraProgramadaJob : IJob
    {
        private readonly IMotorCompraService _motorCompraService;

        public CompraProgramadaJob(IMotorCompraService motorCompraService)
        {
            _motorCompraService = motorCompraService;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            await _motorCompraService.ExecutarCompraProgramadaAsync(DateTime.Now);
        }
    }
}