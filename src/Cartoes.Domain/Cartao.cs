namespace Cartoes.Domain;

public sealed class Cartao
{
    public Guid Id { get; set; }
    public Guid ClienteId { get; set; }
    public int Sequencia { get; set; }
    public decimal Limite { get; set; }
    public DateTime EmitidoEm { get; set; }
}
