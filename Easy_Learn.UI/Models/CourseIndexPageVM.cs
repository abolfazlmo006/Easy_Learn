namespace Easy_Learn.UI.Models
{
    /// <summary>
    /// Courses page model - filtered course list + categories for filtering + current parameters
    /// </summary>
    public class CourseIndexPageVM
    {
        public List<CourseListVM> Courses { get; set; } = new();
        public List<GetCategoryVM> Categories { get; set; } = new();

        // Current filter parameters (for rendering the form and pagination)
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 8;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPrevious { get; set; }
        public bool HasNext { get; set; }

        public string Search { get; set; }
        public int? CategoryId { get; set; }
        public string Level { get; set; }
        public string PriceType { get; set; }
        public string Sort { get; set; }

        public bool HasAnyFilter =>
            !string.IsNullOrWhiteSpace(Search)
            || (CategoryId.HasValue && CategoryId.Value > 0)
            || !string.IsNullOrWhiteSpace(Level)
            || !string.IsNullOrWhiteSpace(PriceType);
    }
}
