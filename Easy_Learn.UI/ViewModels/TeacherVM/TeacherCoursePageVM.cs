using Easy_Learn.UI.ViewModels.Common;
using Easy_Learn.UI.ViewModels.CourseVM;

namespace Easy_Learn.UI.ViewModels.TeacherVM
{
    /// <summary>
    /// Teacher course list page: paging state plus true per-status totals
    /// (computed over the whole filter, not over the current page).
    /// </summary>
    public class TeacherCoursePageVM : PagedViewModel<CourseListVM>
    {
        public int ApprovedCount { get; set; }
        public int PendingCount { get; set; }

        public TeacherCoursePageVM() { }

        public TeacherCoursePageVM(
            IEnumerable<CourseListVM> items,
            int page,
            int pageSize,
            int totalCount,
            int approvedCount,
            int pendingCount)
            : base(items, page, pageSize, totalCount)
        {
            ApprovedCount = approvedCount;
            PendingCount = pendingCount;
        }
    }
}
