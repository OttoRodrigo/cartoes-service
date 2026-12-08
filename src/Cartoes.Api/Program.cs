using Cartoes.Api.Endpoints;
using Cartoes.Api.Middleware;
using Cartoes.Infrastructure;
using Cartoes.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<TratamentoErrosMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.MapCartoesEndpoints();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<CartoesDbContext>().Database.MigrateAsync();
}

app.Run();
