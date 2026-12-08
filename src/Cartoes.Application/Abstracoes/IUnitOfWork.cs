namespace Cartoes.Application.Abstracoes;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
}
