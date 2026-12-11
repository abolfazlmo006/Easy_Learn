namespace Easy_Learn.Application.Common
{
    /// <summary>
    /// One place for the paging contract shared by the list repositories:
    /// page starts at 1, the default page size is 20 and a caller can never ask
    /// for more than 100 rows (the hard cap keeps an unbounded query bounded).
    /// </summary>
    public static class Paging
    {
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;

        public static (int Page, int PageSize) Normalize(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = DefaultPageSize;
            if (pageSize > MaxPageSize) pageSize = MaxPageSize;
            return (page, pageSize);
        }

        public static PagedDto<T> ToPage<T>(List<T> items, int page, int pageSize, int totalCount)
        {
            return new PagedDto<T>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
