using System.Text.Json;
using CompraProgramadaB3.Domain.Interfaces;
using Confluent.Kafka;
using Microsoft.Extensions.Configuration;

namespace CompraProgramadaB3.Infrastructure.Integracoes
{
    public class KafkaProducerService : IMensageriaService
    {
        private readonly string _bootstrapServers;
        private readonly string _topicName;

        public KafkaProducerService(IConfiguration configuration)
        {
            _bootstrapServers = configuration.GetSection("KafkaSettings:BootstrapServers").Value ?? "localhost:9092";
            _topicName = configuration.GetSection("KafkaSettings:IrTopicName").Value ?? "ir-dedo-duro";
        }

        public async Task PublicarEventoIrAsync(object eventoIr)
        {
            // Configuração com Fail-Fast para não travar a API se o Kafka cair
            var config = new ProducerConfig
            {
                BootstrapServers = _bootstrapServers,
                MessageTimeoutMs = 3000, // Desiste após 3 segundos
                SocketTimeoutMs = 3000,
                Acks = Acks.Leader
            };

            using var producer = new ProducerBuilder<Null, string>(config).Build();

            var mensagemJson = JsonSerializer.Serialize(eventoIr);

            try
            {
                await producer.ProduceAsync(_topicName, new Message<Null, string> { Value = mensagemJson });
            }
            catch (Exception ex)
            {
                // Apenas loga o erro e deixa o motor seguir (Simulação)
                Console.WriteLine($"[AVISO] Kafka offline, mas motor seguiu: {ex.Message}");
            }
        }
    }
}