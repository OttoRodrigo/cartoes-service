using Cartoes.Application.Abstracoes;
using Cartoes.Domain;

namespace Cartoes.Application.Cartoes;

public sealed class EmitirCartoesHandler(
    ICartaoRepository repositorio,
    IUnitOfWork unitOfWork,
    TimeProvider relogio) : IEmitirCartoesHandler
{
    public async Task HandleAsync(EmitirCartoesComando comando, CancellationToken ct)
    {
        if (string.Equals(comando.Status, "Negado", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (await repositorio.ExistemParaClienteAsync(comando.ClienteId, ct))
        {
            return;
        }

        var cartoes = EmissaoCartoes.Emitir(
            comando.ClienteId,
            comando.Status,
            comando.LimitePorCartao,
            comando.QuantidadeCartoes,
            relogio.GetUtcNow().UtcDateTime);

        await repositorio.AdicionarAsync(cartoes, ct);
        await unitOfWork.CommitAsync(ct);
    }
}
