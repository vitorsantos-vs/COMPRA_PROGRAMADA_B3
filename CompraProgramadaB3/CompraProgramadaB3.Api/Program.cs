using CompraProgramadaB3.Application.Jobs;
using CompraProgramadaB3.Domain.Interfaces;
using CompraProgramadaB3.Infrastructure.Repositories;
using CompraProgramadaB3.Infrastructure.Repositorios;
using Quartz;

var builder = WebApplication.CreateBuilder(args);

// --- CONFIGURAÇÃO DE CORS (Padreamento Itaú/Enterprise) ---
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularAdminPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:4200") // Origem do seu Angular
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
// ---------------------------------------------------------

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Injeção de Dependências - Repositórios e Serviços
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<ICustodiaRepository, CustodiaRepository>();
builder.Services.AddScoped<IOrdemCompraRepository, OrdemCompraRepository>();
builder.Services.AddScoped<ICotacaoB3Service, CompraProgramadaB3.Infrastructure.Integracoes.CotahistParserService>();
builder.Services.AddScoped<IMensageriaService, CompraProgramadaB3.Infrastructure.Integracoes.KafkaProducerService>();
builder.Services.AddScoped<CompraProgramadaB3.Application.Servicos.IMotorCompraService, CompraProgramadaB3.Application.Servicos.MotorCompraService>();
builder.Services.AddScoped<CompraProgramadaB3.Domain.Interfaces.IContaCorrenteRepository, CompraProgramadaB3.Infrastructure.Repositorios.ContaCorrenteRepository>();
builder.Services.AddScoped<IAtivoB3Repository, AtivoB3Repository>();
builder.Services.AddScoped<ICestaPersonalizadaRepository, CestaPersonalizadaRepository>();

// CQRS - Queries e Commands
builder.Services.AddScoped<CompraProgramadaB3.Application.Queries.IObterCestaAtualQuery, CompraProgramadaB3.Application.Queries.ObterCestaAtualQuery>();
builder.Services.AddScoped<CompraProgramadaB3.Application.Commands.IAtualizarCestaCommand, CompraProgramadaB3.Application.Commands.AtualizarCestaCommand>();

// Configuração do Quartz (Agendamento B3)
builder.Services.AddQuartz(q =>
{
    var jobKey = new JobKey("CompraProgramadaJob");

    q.AddJob<CompraProgramadaJob>(opts => opts.WithIdentity(jobKey));

    q.AddTrigger(opts => opts
        .ForJob(jobKey)
        .WithIdentity("CompraProgramadaTrigger")
        .WithCronSchedule("0 0 10 5,15,25 * ?") // Executa dias 5, 15 e 25 às 10h
    );
});

builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

var app = builder.Build();

// --- ATIVAÇÃO DO CORS (Deve vir antes do MapControllers) ---
app.UseCors("AngularAdminPolicy");
// ---------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();