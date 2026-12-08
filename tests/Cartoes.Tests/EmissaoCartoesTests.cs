using Cartoes.Domain;

namespace Cartoes.Tests;

public class EmissaoCartoesTests
{
    private static readonly DateTime Agora = new(2026, 5, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Emitir_AprovadoComUmCartao_RetornaUmCartaoDeMilReais()
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var cartoes = EmissaoCartoes.Emitir(clienteId, "Aprovado", 1000m, 1, Agora);

        // Assert
        var cartao = Assert.Single(cartoes);
        Assert.Equal(1000m, cartao.Limite);
        Assert.Equal(1, cartao.Sequencia);
        Assert.Equal(clienteId, cartao.ClienteId);
        Assert.Equal(Agora, cartao.EmitidoEm);
    }

    [Fact]
    public void Emitir_AprovadoComDoisCartoes_RetornaDoisCartoesDeCincoMilReaisComSequencias1e2()
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var cartoes = EmissaoCartoes.Emitir(clienteId, "Aprovado", 5000m, 2, Agora);

        // Assert
        Assert.Equal(2, cartoes.Count);
        Assert.All(cartoes, c => Assert.Equal(5000m, c.Limite));
        Assert.Equal([1, 2], cartoes.Select(c => c.Sequencia));
        Assert.Equal(2, cartoes.Select(c => c.Id).Distinct().Count());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1000, 1)]
    [InlineData(5000, 2)]
    public void Emitir_Negado_RetornaListaVazia(int limite, int quantidade)
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var cartoes = EmissaoCartoes.Emitir(clienteId, "Negado", limite, quantidade, Agora);

        // Assert
        Assert.Empty(cartoes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3)]
    public void Emitir_QuantidadeForaDeUmADois_LancaPropostaInvalidaException(int quantidade)
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var acao = () => EmissaoCartoes.Emitir(clienteId, "Aprovado", 1000m, quantidade, Agora);

        // Assert
        Assert.Throws<PropostaInvalidaException>(acao);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public void Emitir_LimiteMenorOuIgualAZero_LancaPropostaInvalidaException(int limite)
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var acao = () => EmissaoCartoes.Emitir(clienteId, "Aprovado", limite, 1, Agora);

        // Assert
        Assert.Throws<PropostaInvalidaException>(acao);
    }

    [Fact]
    public void Emitir_StatusDesconhecido_LancaPropostaInvalidaException()
    {
        // Arrange
        var clienteId = Guid.NewGuid();

        // Act
        var acao = () => EmissaoCartoes.Emitir(clienteId, "Pendente", 1000m, 1, Agora);

        // Assert
        Assert.Throws<PropostaInvalidaException>(acao);
    }
}
