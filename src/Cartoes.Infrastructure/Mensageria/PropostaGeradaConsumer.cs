using Cartoes.Application.Cartoes;
using Credito.Contratos;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Cartoes.Infrastructure.Mensageria;

public sealed class PropostaGeradaConsumer(
    IEmitirCartoesHandler handler,
    ILogger<PropostaGeradaConsumer> logger) : IConsumer<PropostaGerada>
{
    public async Task Consume(ConsumeContext<PropostaGerada> context)
    {
        var msg = context.Message;
        var tentativa = context.GetRetryAttempt() + 1;
        logger.LogInformation(
            "Processando PropostaGerada. ClienteId={ClienteId} Tentativa={Tentativa}",
            msg.ClienteId, tentativa);
        try
        {
            var comando = new EmitirCartoesComando(
                msg.ClienteId, msg.Status, msg.LimitePorCartao, msg.QuantidadeCartoes);
            await handler.HandleAsync(comando, context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Falha ao processar PropostaGerada. ClienteId={ClienteId} Tentativa={Tentativa}",
                msg.ClienteId, tentativa);
            throw;
        }
    }
}
