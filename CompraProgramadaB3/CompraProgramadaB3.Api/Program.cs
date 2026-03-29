using CompraProgramadaB3.Application.Jobs;
using CompraProgramadaB3.Domain.Interfaces;
using CompraProgramadaB3.Infrastructure.Repositories;
using CompraProgramadaB3.Infrastructure.Repositorios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Quartz;
using System.Text;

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
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Insira o token JWT desta maneira: Bearer {seu token}"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// =========================================================
// --- CONFIGURAÇÃO DE SEGURANÇA (JWT) ---
// =========================================================
var jwtKey = builder.Configuration["Jwt:Key"] ?? "ChaveSeguraDeFallbackParaDev12345!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});
// =========================================================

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

builder.Services.AddHostedService<CompraProgramadaB3.Api.Workers.MotorBackgroundService>();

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

// =========================================================
// --- LIGANDO OS PORTEIROS (Obrigatório nesta ordem!) ---
// =========================================================
app.UseAuthentication(); // 1º Lê o crachá (Token)
app.UseAuthorization();  // 2º Verifica se o crachá tem permissão pra entrar

app.MapControllers();

app.Run();