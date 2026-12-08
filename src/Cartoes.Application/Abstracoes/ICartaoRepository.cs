using Cartoes.Domain;

namespace Cartoes.Application.Abstracoes;

public interface ICartaoRepository
{
    Task<bool> ExistemParaClienteAsync(Guid clienteId, CancellationToken ct);
    Task AdicionarAsync(IEnumerable<Cartao> cartoes, CancellationToken ct);
    Task<IReadOnlyList<Cartao>> ListarPorClienteAsync(Guid clienteId, CancellationToken ct);
}
