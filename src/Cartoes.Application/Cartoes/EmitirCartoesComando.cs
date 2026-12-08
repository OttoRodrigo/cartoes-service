namespace Cartoes.Application.Cartoes;

public record EmitirCartoesComando(Guid ClienteId, string Status, decimal LimitePorCartao, int QuantidadeCartoes);
