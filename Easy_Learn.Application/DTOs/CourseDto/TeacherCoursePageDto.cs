namespace Easy_Learn.Application.DTOs.CourseDto
{
    /// <summary>
    /// Teacher course page: the page of courses plus the per-status totals over the
    /// whole teacher filter (not just the page), so the panel counters stay true totals.
    /// </summary>
    public class TeacherCoursePageDto : PagedDto<CourseListDto>
    {
        public int ApprovedCount { get; set; }
        public int PendingCount { get; set; }
    }
}
