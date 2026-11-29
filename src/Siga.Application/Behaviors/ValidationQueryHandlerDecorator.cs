using System.Text.Json;
using FluentValidation;
using Siga.Application.Abstractions.Messaging;
using Siga.Domain.Common;

namespace Siga.Application.Behaviors;

internal sealed class ValidationQueryHandlerDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> inner,
    IEnumerable<IValidator<TQuery>> validators) : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken ct)
    {
        var failures = new List<FieldError>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(query, ct);
            failures.AddRange(result.Errors.Select(f => new FieldError(
                JsonNamingPolicy.CamelCase.ConvertName(f.PropertyName), f.ErrorCode, f.ErrorMessage)));
        }

        return failures.Count == 0
            ? await inner.Handle(query, ct)
            : new ValidationError(failures);
    }
}
