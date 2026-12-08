using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.TeacherVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Aggregated statistics for the teacher dashboard.</summary>
        System.Threading.Tasks.Task<TeacherDashboardVM> TeacherDashboardAsync();

        /// <summary>Details of one of the teacher's own courses.</summary>
        System.Threading.Tasks.Task<TeacherCourseDetailVM> TeacherCourseDetailAsync(int id);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<TeacherDashboardVM> TeacherDashboardAsync()
        {
            return await _httpClient.GetFromJsonAsync<TeacherDashboardVM>("api/Teacher/Dashboard")
                ?? new TeacherDashboardVM();
        }

        public virtual async System.Threading.Tasks.Task<TeacherCourseDetailVM> TeacherCourseDetailAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<TeacherCourseDetailVM>($"api/Teacher/CourseDetail/{id}");
        }
    }
}
