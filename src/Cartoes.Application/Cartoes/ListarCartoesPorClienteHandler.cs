using Cartoes.Application.Abstracoes;

namespace Cartoes.Application.Cartoes;

public sealed class ListarCartoesPorClienteHandler(ICartaoRepository repositorio) : IListarCartoesPorClienteHandler
{
    public async Task<IReadOnlyList<CartaoDto>> HandleAsync(Guid clienteId, CancellationToken ct)
    {
        var cartoes = await repositorio.ListarPorClienteAsync(clienteId, ct);
        return cartoes
            .OrderBy(c => c.Sequencia)
            .Select(c => new CartaoDto(c.Id, c.Sequencia, c.Limite, c.EmitidoEm))
            .ToList();
    }
}
