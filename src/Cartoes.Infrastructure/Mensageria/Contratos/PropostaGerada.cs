namespace Credito.Contratos;

public record PropostaGerada(
    Guid ClienteId, int Score, string Status,
    decimal LimitePorCartao, int QuantidadeCartoes);
