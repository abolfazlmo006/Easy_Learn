using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Courses with moderation filters.</summary>
        System.Threading.Tasks.Task<PagedVM<AdminCourseListVM>> AdminCoursesAsync(
            int page, int pageSize, string search, string status);

        /// <summary>Reject a course with a reason.</summary>
        System.Threading.Tasks.Task<Response> AdminRejectCourseAsync(int id, string reason);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<PagedVM<AdminCourseListVM>> AdminCoursesAsync(
            int page, int pageSize, string search, string status)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");

            var result = await _httpClient.GetFromJsonAsync<PagedVM<AdminCourseListVM>>(
                $"api/Admin/Courses?{string.Join("&", qs)}");

            return result ?? new PagedVM<AdminCourseListVM>();
        }

        public virtual async System.Threading.Tasks.Task<Response> AdminRejectCourseAsync(int id, string reason)
        {
            var response = await _httpClient.PostAsync(
                $"api/Admin/Course/{id}/Reject?reason={Uri.EscapeDataString(reason)}", content: null);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
