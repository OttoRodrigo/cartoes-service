using Cartoes.Application.Abstracoes;
using Cartoes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cartoes.Infrastructure.Persistence;

public sealed class CartaoRepository(CartoesDbContext db) : ICartaoRepository
{
    public Task<bool> ExistemParaClienteAsync(Guid clienteId, CancellationToken ct)
        => db.Cartoes.AnyAsync(c => c.ClienteId == clienteId, ct);

    public Task AdicionarAsync(IEnumerable<Cartao> cartoes, CancellationToken ct)
    {
        db.Cartoes.AddRange(cartoes);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Cartao>> ListarPorClienteAsync(Guid clienteId, CancellationToken ct)
        => await db.Cartoes.AsNoTracking()
            .Where(c => c.ClienteId == clienteId)
            .OrderBy(c => c.Sequencia)
            .ToListAsync(ct);
}
