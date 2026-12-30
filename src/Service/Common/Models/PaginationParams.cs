namespace Idtp.Service.Common.Models;

public sealed record PaginationParams
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    public int Page { get; }
    public int PageSize { get; }
    public int Offset => (Page - 1) * PageSize;

    public PaginationParams(int? page = null, int? pageSize = null)
    {
        Page = page is null or < 1 ? DefaultPage : page.Value;
        PageSize = pageSize switch
        {
            null or < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            var value => value.Value
        };
    }
}
