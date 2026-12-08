using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Questions with paging and search.</summary>
        System.Threading.Tasks.Task<PagedVM<AdminQuestionListVM>> AdminQuestionsAsync(int page, int pageSize, string search);

        /// <summary>Question detail with answers.</summary>
        System.Threading.Tasks.Task<AdminQuestionDetailVM> AdminQuestionDetailAsync(int id);

        /// <summary>Delete a question and its answers.</summary>
        System.Threading.Tasks.Task<Response> AdminDeleteQuestionAsync(int id);

        /// <summary>Delete a single answer.</summary>
        System.Threading.Tasks.Task<Response> AdminDeleteAnswerAsync(int id);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<PagedVM<AdminQuestionListVM>> AdminQuestionsAsync(
            int page, int pageSize, string search)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");

            var result = await _httpClient.GetFromJsonAsync<PagedVM<AdminQuestionListVM>>(
                $"api/Admin/Questions?{string.Join("&", qs)}");

            return result ?? new PagedVM<AdminQuestionListVM>();
        }

        public virtual async System.Threading.Tasks.Task<AdminQuestionDetailVM> AdminQuestionDetailAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<AdminQuestionDetailVM>($"api/QuestionCourse/{id}");
        }

        public virtual async System.Threading.Tasks.Task<Response> AdminDeleteQuestionAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/Admin/Question/{id}");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }

        public virtual async System.Threading.Tasks.Task<Response> AdminDeleteAnswerAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/Admin/Answer/{id}");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
