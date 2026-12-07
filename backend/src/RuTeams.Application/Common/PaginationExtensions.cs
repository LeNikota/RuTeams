using Microsoft.EntityFrameworkCore;

namespace RuTeams.Application.Common;

public static class PaginationExtensions
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Normalize(int page, int pageSize) => (Math.Max(page, 1), pageSize switch
    {
        < 1 => DefaultPageSize,
        > MaxPageSize => MaxPageSize,
        _ => pageSize
    });

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page, int pageSize, CancellationToken ct)
    {
        var (normalizedPage, normalizedPageSize) = Normalize(page, pageSize);
        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, normalizedPage, normalizedPageSize, totalCount);
    }
}