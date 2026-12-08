using Cartoes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cartoes.Infrastructure.Persistence;

public class CartoesDbContext(DbContextOptions<CartoesDbContext> options) : DbContext(options)
{
    public DbSet<Cartao> Cartoes => Set<Cartao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(CartoesDbContext).Assembly);
}
