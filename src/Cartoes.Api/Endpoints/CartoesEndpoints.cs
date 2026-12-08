using Cartoes.Application.Cartoes;

namespace Cartoes.Api.Endpoints;

public static class CartoesEndpoints
{
    public static IEndpointRouteBuilder MapCartoesEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/cartoes/{clienteId}", ConsultarPorClienteAsync)
            .WithName("ListarCartoesPorCliente")
            .WithTags("Cartoes")
            .Produces<IReadOnlyList<CartaoDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return app;
    }

    // clienteId chega como string: o GUID e validado antes de qualquer consulta ao banco.
    public static async Task<IResult> ConsultarPorClienteAsync(
        string clienteId, IListarCartoesPorClienteHandler handler, CancellationToken ct)
    {
        if (!Guid.TryParse(clienteId, out var id))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["clienteId"] = ["O clienteId informado nao e um GUID valido."] },
                title: "Requisicao invalida.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var cartoes = await handler.HandleAsync(id, ct);
        return Results.Ok(cartoes);
    }
}
