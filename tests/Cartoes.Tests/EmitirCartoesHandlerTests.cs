using Cartoes.Application.Abstracoes;
using Cartoes.Application.Cartoes;
using Cartoes.Domain;

namespace Cartoes.Tests;

public class EmitirCartoesHandlerTests
{
    private sealed class RepositorioFake : ICartaoRepository
    {
        public List<Cartao> Cartoes { get; } = [];
        public Task<bool> ExistemParaClienteAsync(Guid clienteId, CancellationToken ct) =>
            Task.FromResult(Cartoes.Any(c => c.ClienteId == clienteId));
        public Task AdicionarAsync(IEnumerable<Cartao> cartoes, CancellationToken ct)
        {
            Cartoes.AddRange(cartoes);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<Cartao>> ListarPorClienteAsync(Guid clienteId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Cartao>>(Cartoes.Where(c => c.ClienteId == clienteId).ToList());
    }

    private sealed class UnitOfWorkFake : IUnitOfWork
    {
        public int Commits { get; private set; }
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }

    private static (EmitirCartoesHandler Handler, RepositorioFake Repo, UnitOfWorkFake Uow) Criar()
    {
        var repo = new RepositorioFake();
        var uow = new UnitOfWorkFake();
        return (new EmitirCartoesHandler(repo, uow, TimeProvider.System), repo, uow);
    }

    [Fact]
    public async Task HandleAsync_AprovadoComDoisCartoes_EmiteDoisCartoesComUmCommit()
    {
        // Arrange
        var (handler, repo, uow) = Criar();
        var clienteId = Guid.NewGuid();
        // Act
        await handler.HandleAsync(new EmitirCartoesComando(clienteId, "Aprovado", 5000m, 2), CancellationToken.None);
        // Assert
        Assert.Equal(2, repo.Cartoes.Count);
        Assert.All(repo.Cartoes, c => Assert.Equal(5000m, c.Limite));
        Assert.Equal(1, uow.Commits);
    }

    [Fact]
    public async Task HandleAsync_ProcessadoDuasVezes_MantemMesmaQuantidadeDeCartoesDeUmProcessamento()
    {
        // Arrange
        var (handler, repo, uow) = Criar();
        var comando = new EmitirCartoesComando(Guid.NewGuid(), "Aprovado", 5000m, 2);
        await handler.HandleAsync(comando, CancellationToken.None);
        var aposUm = repo.Cartoes.Count;
        // Act
        await handler.HandleAsync(comando, CancellationToken.None);
        await handler.HandleAsync(comando, CancellationToken.None);
        // Assert
        Assert.Equal(2, aposUm);
        Assert.Equal(aposUm, repo.Cartoes.Count);
        Assert.Equal(1, uow.Commits);
    }

    [Fact]
    public async Task HandleAsync_Negado_NaoGravaNemFazCommit()
    {
        // Arrange
        var (handler, repo, uow) = Criar();
        // Act
        await handler.HandleAsync(new EmitirCartoesComando(Guid.NewGuid(), "Negado", 0m, 0), CancellationToken.None);
        // Assert
        Assert.Empty(repo.Cartoes);
        Assert.Equal(0, uow.Commits);
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(3, 1000)]
    [InlineData(1, 0)]
    public async Task HandleAsync_PropostaInvalida_LancaExcecaoSemGravar(int quantidade, int limite)
    {
        // Arrange
        var (handler, repo, uow) = Criar();
        var comando = new EmitirCartoesComando(Guid.NewGuid(), "Aprovado", limite, quantidade);
        // Act
        var ex = await Record.ExceptionAsync(() => handler.HandleAsync(comando, CancellationToken.None));
        // Assert
        Assert.IsType<PropostaInvalidaException>(ex);
        Assert.Empty(repo.Cartoes);
        Assert.Equal(0, uow.Commits);
    }

    [Fact]
    public async Task ListarCartoesPorCliente_ClienteComCartoes_RetornaCartoesOrdenadosPorSequencia()
    {
        // Arrange
        var (handler, repo, _) = Criar();
        var clienteId = Guid.NewGuid();
        await handler.HandleAsync(new EmitirCartoesComando(clienteId, "Aprovado", 1000m, 2), CancellationToken.None);
        await handler.HandleAsync(new EmitirCartoesComando(Guid.NewGuid(), "Aprovado", 1000m, 1), CancellationToken.None);
        var listar = new ListarCartoesPorClienteHandler(repo);
        // Act
        var resultado = await listar.HandleAsync(clienteId, CancellationToken.None);
        // Assert
        Assert.Equal([1, 2], resultado.Select(c => c.Sequencia));
    }

    [Fact]
    public async Task ListarCartoesPorCliente_ClienteSemCartoes_RetornaListaVazia()
    {
        // Arrange
        var listar = new ListarCartoesPorClienteHandler(new RepositorioFake());
        // Act
        var resultado = await listar.HandleAsync(Guid.NewGuid(), CancellationToken.None);
        // Assert
        Assert.Empty(resultado);
    }
}
