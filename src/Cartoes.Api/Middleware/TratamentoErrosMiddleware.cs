using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cartoes.Api.Middleware;

// Converte falhas de conectividade com o banco em 503 ProblemDetails; demais erros viram 500.
public sealed class TratamentoErrosMiddleware(RequestDelegate next, ILogger<TratamentoErrosMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Cliente desconectou: nada a responder.
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or DbUpdateException)
        {
            logger.LogError(ex, "Banco de dados indisponivel.");
            await EscreverAsync(context, StatusCodes.Status503ServiceUnavailable,
                "Servico indisponivel.", "Nao foi possivel acessar o banco de dados. Tente novamente.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro nao tratado.");
            await EscreverAsync(context, StatusCodes.Status500InternalServerError,
                "Erro interno.", "Ocorreu um erro inesperado.");
        }
    }

    private static async Task EscreverAsync(HttpContext context, int status, string titulo, string detalhe)
    {
        if (context.Response.HasStarted) return;
        context.Response.Clear();
        context.Response.StatusCode = status;
        await Results.Problem(title: titulo, detail: detalhe, statusCode: status).ExecuteAsync(context);
    }
}
