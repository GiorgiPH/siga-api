using Microsoft.Extensions.Time.Testing;
using Siga.Application.Features.Income.GetIncomeDashboard;

namespace Siga.Application.UnitTests.Features.Income;

public sealed class GetIncomeDashboardQueryValidatorTests
{
    private readonly GetIncomeDashboardQueryValidator _validator =
        new(new FakeTimeProvider(new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero)));

    [Theory]
    [InlineData(2000)]
    [InlineData(2026)]
    [InlineData(2027)]
    public void Validate_YearInRange_IsValid(int year) =>
        _validator.Validate(new GetIncomeDashboardQuery(year)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(1999)]
    [InlineData(2028)]
    public void Validate_YearOutOfRange_ReturnsOutOfRange(int year)
    {
        var result = _validator.Validate(new GetIncomeDashboardQuery(year));

        result.IsValid.ShouldBeFalse();
        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Year");
        error.ErrorCode.ShouldBe("OUT_OF_RANGE");
    }
}
