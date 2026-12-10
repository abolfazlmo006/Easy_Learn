namespace Easy_Learn.UI.ViewModels.Common
{
    /// <summary>
    /// Pagination state shared by list pages. Kept non-generic so the shared
    /// _Pagination partial can render any paged list without knowing the item type.
    /// </summary>
    public class PagedViewModel
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }

    /// <summary>A page of items together with its pagination state.</summary>
    public class PagedViewModel<T> : PagedViewModel
    {
        public List<T> Items { get; set; } = new();

        public PagedViewModel() { }

        public PagedViewModel(IEnumerable<T> items, int page, int pageSize, int totalCount)
        {
            Items = items?.ToList() ?? new List<T>();
            Page = page;
            PageSize = pageSize;
            TotalCount = totalCount;
        }
    }
}
