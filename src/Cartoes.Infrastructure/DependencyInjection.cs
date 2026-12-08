using Cartoes.Application.Abstracoes;
using Cartoes.Application.Cartoes;
using Cartoes.Infrastructure.Mensageria;
using MassTransit;
using Cartoes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cartoes.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres nao configurada.");

        services.AddDbContext<CartoesDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<ICartaoRepository, CartaoRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IEmitirCartoesHandler, EmitirCartoesHandler>();
        services.AddScoped<IListarCartoesPorClienteHandler, ListarCartoesPorClienteHandler>();

        var host = configuration["RabbitMq:Host"] ?? "localhost";
        var usuario = configuration["RabbitMq:Username"]
            ?? throw new InvalidOperationException("RabbitMq:Username nao configurado.");
        var senha = configuration["RabbitMq:Password"]
            ?? throw new InvalidOperationException("RabbitMq:Password nao configurado.");

        services.AddMassTransit(x =>
        {
            x.AddConsumer<PropostaGeradaConsumer>();
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(host, "/", h =>
                {
                    h.Username(usuario);
                    h.Password(senha);
                });
                cfg.ReceiveEndpoint("cartoes-proposta-gerada", e =>
                {
                    e.ConfigureConsumeTopology = true;
                    e.UseMessageRetry(r => r.Intervals(
                        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4)));
                    e.ConfigureConsumer<PropostaGeradaConsumer>(context);
                });
            });
        });
        return services;
    }
}
