namespace Cartoes.Domain;

public static class EmissaoCartoes
{
    private const string StatusAprovado = "Aprovado";
    private const string StatusNegado = "Negado";
    private const int QuantidadeMinima = 1;
    private const int QuantidadeMaxima = 2;

    public static IReadOnlyList<Cartao> Emitir(
        Guid clienteId, string status, decimal limite, int quantidade, DateTime agora)
    {
        if (string.Equals(status, StatusNegado, StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        if (!string.Equals(status, StatusAprovado, StringComparison.OrdinalIgnoreCase))
        {
            throw new PropostaInvalidaException($"Status de proposta desconhecido: '{status}'.");
        }

        if (quantidade < QuantidadeMinima || quantidade > QuantidadeMaxima)
        {
            throw new PropostaInvalidaException(
                $"Quantidade de cartoes deve estar entre {QuantidadeMinima} e {QuantidadeMaxima}, recebido {quantidade}.");
        }

        if (limite <= 0)
        {
            throw new PropostaInvalidaException("Limite por cartao deve ser maior que zero.");
        }

        return Enumerable.Range(1, quantidade)
            .Select(sequencia => new Cartao
            {
                Id = Guid.NewGuid(),
                ClienteId = clienteId,
                Sequencia = sequencia,
                Limite = limite,
                EmitidoEm = agora
            })
            .ToList();
    }
}
