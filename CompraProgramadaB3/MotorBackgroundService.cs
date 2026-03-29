using CompraProgramadaB3.Application.Servicos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CompraProgramadaB3.Api.Workers
{
    // A classe herda de BackgroundService, o que diz ao .NET: "Rode isso em segundo plano para sempre"
    public class MotorBackgroundService : BackgroundService
    {
        private readonly ILogger<MotorBackgroundService> _logger;
        private readonly IServiceProvider _serviceProvider;

        public MotorBackgroundService(ILogger<MotorBackgroundService> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("=== [ROBÔ B3] Iniciado. Aguardando o ciclo de processamento... ===");

            // O Loop infinito que mantém o robô vivo enquanto a API estiver no ar
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation($"\n[ROBÔ B3] ACORDOU! Iniciando varredura e compras às {DateTime.Now:HH:mm:ss}");

                    // Como o BackgroundService é um "Singleton" (único) e o nosso Motor é "Scoped" (por requisição),
                    // nós precisamos criar um escopo manual para pegar o Motor e o Banco de Dados com segurança.
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var motorService = scope.ServiceProvider.GetRequiredService<IMotorCompraService>();

                        // Manda o Motor rodar as compras do dia!
                        await motorService.ExecutarCompraProgramadaAsync(DateTime.Now);
                    }

                    _logger.LogInformation("[ROBÔ B3] Trabalho concluído! Voltando a dormir.\n");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"[ROBÔ B3] ERRO FATAL DURANTE A EXECUÇÃO: {ex.Message}");
                }

                // O tempo que o Robô vai dormir. 
                // Para o nosso MVP e testes: Vai rodar a cada 2 minutos.
                // Na vida real: Poderíamos colocar TimeSpan.FromHours(24) ou calcular o tempo até as 18h00.
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }
        }
    }
}