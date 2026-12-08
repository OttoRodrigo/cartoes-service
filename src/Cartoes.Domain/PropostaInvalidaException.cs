namespace Cartoes.Domain;

public sealed class PropostaInvalidaException : Exception
{
    public PropostaInvalidaException(string mensagem) : base(mensagem)
    {
    }
}
