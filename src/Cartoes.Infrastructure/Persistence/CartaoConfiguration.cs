using Cartoes.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cartoes.Infrastructure.Persistence;

public sealed class CartaoConfiguration : IEntityTypeConfiguration<Cartao>
{
    public void Configure(EntityTypeBuilder<Cartao> builder)
    {
        builder.ToTable("Cartoes");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.ClienteId).IsRequired();
        builder.Property(c => c.Sequencia).IsRequired();
        builder.Property(c => c.Limite).HasColumnType("numeric(12,2)").IsRequired();
        builder.Property(c => c.EmitidoEm).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(c => new { c.ClienteId, c.Sequencia }).IsUnique();
        builder.HasIndex(c => c.ClienteId);
    }
}
