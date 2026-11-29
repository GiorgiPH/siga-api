using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Siga.Application.Abstractions.Messaging;
using Siga.Domain.Common;

namespace Siga.Application.Behaviors;

internal sealed partial class LoggingQueryHandlerDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    ILogger<LoggingQueryHandlerDecorator<TQuery, TResponse>> logger) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken ct)
    {
        var name = typeof(TQuery).Name;            // NUNCA registrar el contenido de la query
        var sw = Stopwatch.StartNew();
        var result = await inner.Handle(query, ct);
        sw.Stop();

        if (result.IsFailure)
            LogFailed(logger, name, result.Error.Code, sw.ElapsedMilliseconds);
        else
            LogCompleted(logger, name, sw.ElapsedMilliseconds);

        return result;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Query} falló con {ErrorCode} en {ElapsedMs} ms")]
    private static partial void LogFailed(ILogger logger, string query, string errorCode, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Query} completado en {ElapsedMs} ms")]
    private static partial void LogCompleted(ILogger logger, string query, long elapsedMs);
}
