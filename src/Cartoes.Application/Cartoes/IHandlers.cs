namespace Cartoes.Application.Cartoes;

public interface IEmitirCartoesHandler
{
    Task HandleAsync(EmitirCartoesComando comando, CancellationToken ct);
}

public interface IListarCartoesPorClienteHandler
{
    Task<IReadOnlyList<CartaoDto>> HandleAsync(Guid clienteId, CancellationToken ct);
}
