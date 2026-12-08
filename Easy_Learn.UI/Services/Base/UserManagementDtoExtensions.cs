namespace Easy_Learn.UI.Services.Base
{
    /// <summary>
    /// Paged result - mirror of the API-side PagedDto
    /// </summary>
    public class PagedVM<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }

    /// <summary>User with roles - mirror of the API-side GetUserDto</summary>
    public class GetUserDto
    {
        public string Id { get; set; } = default!;
        public string UserName { get; set; } = default!;
        public string Full_Name { get; set; } = default!;
        public string Email { get; set; } = default!;
        public int Age { get; set; }
        public bool EmailConfirmed { get; set; }
        public System.Collections.Generic.List<string> Roles { get; set; }
    }
}
