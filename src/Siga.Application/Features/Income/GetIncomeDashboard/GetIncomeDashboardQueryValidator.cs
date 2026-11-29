using FluentValidation;

namespace Siga.Application.Features.Income.GetIncomeDashboard;

internal sealed class GetIncomeDashboardQueryValidator : AbstractValidator<GetIncomeDashboardQuery>
{
    public GetIncomeDashboardQueryValidator(TimeProvider clock)
    {
        RuleFor(q => q.Year)
            .Must(year => year >= GetIncomeDashboardQuery.MinYear && year <= clock.GetUtcNow().Year + 1)
            .WithErrorCode("OUT_OF_RANGE")
            .WithMessage($"El año debe estar entre {GetIncomeDashboardQuery.MinYear} y el año siguiente al actual.");
    }
}
