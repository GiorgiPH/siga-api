using FluentValidation;

namespace Siga.Application.Features.Sales.GetSalesDashboard;

internal sealed class GetSalesDashboardQueryValidator : AbstractValidator<GetSalesDashboardQuery>
{
    public GetSalesDashboardQueryValidator(TimeProvider clock)
    {
        RuleFor(q => q.Year)
            .Must(year => year >= GetSalesDashboardQuery.MinYear && year <= clock.GetUtcNow().Year + 1)
            .WithErrorCode("OUT_OF_RANGE")
            .WithMessage($"El año debe estar entre {GetSalesDashboardQuery.MinYear} y el año siguiente al actual.");
    }
}
