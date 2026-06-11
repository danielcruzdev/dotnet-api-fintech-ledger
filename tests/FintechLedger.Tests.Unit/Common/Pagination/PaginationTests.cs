using FintechLedger.Api.Common.Pagination;
using FluentAssertions;

namespace FintechLedger.Tests.Unit.Common.Pagination;

public sealed class PaginationTests
{
    [Fact]
    public void PagedRequest_WhenCreatedWithoutArguments_UsesDefaults()
    {
        PagedRequest request = new();

        request.Page.Should().Be(1);
        request.PageSize.Should().Be(20);
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    [InlineData(100, 20, 5)]
    public void Create_CalculatesTotalPages(
        int totalCount,
        int pageSize,
        int expectedTotalPages)
    {
        PagedResponse<string> response = PagedResponse<string>.Create(
            [],
            page: 1,
            pageSize,
            totalCount);

        response.TotalPages.Should().Be(expectedTotalPages);
        response.TotalCount.Should().Be(totalCount);
        response.PageSize.Should().Be(pageSize);
    }

    [Fact]
    public void Create_WhenPageSizeIsNotPositive_ThrowsArgumentOutOfRangeException()
    {
        Action action = () => PagedResponse<string>.Create([], page: 1, pageSize: 0, totalCount: 0);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }
}
