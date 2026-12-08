using Cartoes.Application.Abstracoes;

namespace Cartoes.Infrastructure.Persistence;

public sealed class UnitOfWork(CartoesDbContext db) : IUnitOfWork
{
    public Task CommitAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
