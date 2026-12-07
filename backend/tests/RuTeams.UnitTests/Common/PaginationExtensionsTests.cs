using RuTeams.Application.Common;
using Shouldly;
using Xunit;

namespace RuTeams.UnitTests.Common;

public sealed class PaginationExtensionsTests
{
    [Theory]
    [InlineData(0, 20, 1, 20)]
    [InlineData(-5, 20, 1, 20)]
    [InlineData(2, 0, 2, PaginationExtensions.DefaultPageSize)]
    [InlineData(2, -1, 2, PaginationExtensions.DefaultPageSize)]
    [InlineData(3, 1000, 3, PaginationExtensions.MaxPageSize)]
    [InlineData(4, 55, 4, 55)]
    public void Normalize_clamps_page_and_page_size(int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        var (normalizedPage, normalizedPageSize) = PaginationExtensions.Normalize(page, pageSize);

        normalizedPage.ShouldBe(expectedPage);
        normalizedPageSize.ShouldBe(expectedPageSize);
    }

    [Fact]
    public void PagedResult_computes_total_pages()
    {
        var result = new PagedResult<int>([1, 2, 3], 1, 20, 45);

        result.TotalPages.ShouldBe(3);
    }

    [Fact]
    public void PagedResult_with_no_items_has_zero_total_pages()
    {
        new PagedResult<int>([], 1, 20, 0).TotalPages.ShouldBe(0);
    }
}