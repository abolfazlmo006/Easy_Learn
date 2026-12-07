namespace Easy_learn.WebApi.Services.Base
{
    /// <summary>
    /// نتیجه‌ی صفحه‌بندی‌شده‌ی عمومی — برای گزارش عملیات و مدیریت کاربران
    /// </summary>
    public class PagedDto<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }
}
