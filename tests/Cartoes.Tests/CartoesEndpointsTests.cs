using System.Text.Json;
using Cartoes.Api.Endpoints;
using Cartoes.Application.Cartoes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Cartoes.Tests;

public class CartoesEndpointsTests
{
    private sealed class HandlerFake(IReadOnlyList<CartaoDto> resultado) : IListarCartoesPorClienteHandler
    {
        public int Chamadas { get; private set; }
        public Task<IReadOnlyList<CartaoDto>> HandleAsync(Guid clienteId, CancellationToken ct)
        {
            Chamadas++;
            return Task.FromResult(resultado);
        }
    }

    private static async Task<(int Status, string Corpo)> ExecutarAsync(IResult resultado)
    {
        var ctx = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider()
        };
        ctx.Response.Body = new MemoryStream();
        await resultado.ExecuteAsync(ctx);
        ctx.Response.Body.Position = 0;
        return (ctx.Response.StatusCode, await new StreamReader(ctx.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public async Task Consultar_ClienteComCartoes_Retorna200ComLista()
    {
        // Arrange
        var cartoes = new List<CartaoDto>
        {
            new(Guid.NewGuid(), 1, 5000m, DateTime.UtcNow),
            new(Guid.NewGuid(), 2, 5000m, DateTime.UtcNow)
        };
        var handler = new HandlerFake(cartoes);
        // Act
        var (status, corpo) = await ExecutarAsync(
            await CartoesEndpoints.ConsultarPorClienteAsync(Guid.NewGuid().ToString(), handler, CancellationToken.None));
        // Assert
        Assert.Equal(200, status);
        Assert.Equal(2, JsonDocument.Parse(corpo).RootElement.GetArrayLength());
        Assert.Equal(1, handler.Chamadas);
    }

    [Fact]
    public async Task Consultar_ClienteSemCartoes_Retorna200ComListaVazia()
    {
        // Arrange
        var handler = new HandlerFake([]);
        // Act
        var (status, corpo) = await ExecutarAsync(
            await CartoesEndpoints.ConsultarPorClienteAsync(Guid.NewGuid().ToString(), handler, CancellationToken.None));
        // Assert
        Assert.Equal(200, status);
        Assert.Equal(0, JsonDocument.Parse(corpo).RootElement.GetArrayLength());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123")]
    [InlineData("zzzzzzzz-zzzz-zzzz-zzzz-zzzzzzzzzzzz")]
    public async Task Consultar_IdInvalido_Retorna400SemChamarRepositorio(string clienteId)
    {
        // Arrange
        var handler = new HandlerFake([]);
        // Act
        var (status, corpo) = await ExecutarAsync(
            await CartoesEndpoints.ConsultarPorClienteAsync(clienteId, handler, CancellationToken.None));
        // Assert
        Assert.Equal(400, status);
        Assert.Contains("clienteId", corpo);
        Assert.Equal(0, handler.Chamadas);
    }
}
