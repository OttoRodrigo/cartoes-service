namespace Cartoes.Application.Cartoes;

public record CartaoDto(Guid Id, int Sequencia, decimal Limite, DateTime EmitidoEm);
