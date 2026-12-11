namespace Easy_Learn.UI.Services.Base
{
    /// <summary>
    /// Teacher course page - mirror of the API-side TeacherCoursePageDto:
    /// the page plus the per-status totals over the whole teacher filter.
    /// </summary>
    public class TeacherCoursePagedVM : PagedVM<CourseListDto>
    {
        public int ApprovedCount { get; set; }
        public int PendingCount { get; set; }
    }
}
