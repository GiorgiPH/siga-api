using Microsoft.Extensions.Time.Testing;
using Siga.Application.Features.Sales.GetSalesDashboard;

namespace Siga.Application.UnitTests.Features.Sales;

public sealed class GetSalesDashboardQueryValidatorTests
{
    private readonly GetSalesDashboardQueryValidator _validator =
        new(new FakeTimeProvider(new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero)));

    [Theory]
    [InlineData(2000)]
    [InlineData(2026)]
    [InlineData(2027)]
    public void Validate_YearInRange_IsValid(int year) =>
        _validator.Validate(new GetSalesDashboardQuery(year)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(1999)]
    [InlineData(2028)]
    public void Validate_YearOutOfRange_ReturnsOutOfRange(int year)
    {
        var result = _validator.Validate(new GetSalesDashboardQuery(year));

        result.IsValid.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Year");
        error.ErrorCode.ShouldBe("OUT_OF_RANGE");
    }
}
