using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.TeacherVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Question inbox for the teacher's courses.</summary>
        System.Threading.Tasks.Task<PagedVM<TeacherQuestionVM>> TeacherQuestionsAsync(int page, int pageSize);

        /// <summary>Comments on the teacher's courses.</summary>
        System.Threading.Tasks.Task<PagedVM<TeacherCommentVM>> TeacherCommentsAsync(int page, int pageSize);

        /// <summary>Sales and revenue of the teacher's courses.</summary>
        System.Threading.Tasks.Task<TeacherSalesVM> TeacherSalesAsync(int page, int pageSize);

        /// <summary>Question detail with its answers.</summary>
        System.Threading.Tasks.Task<TeacherQuestionDetailVM> TeacherQuestionDetailAsync(int id);

        /// <summary>Post an answer to a course question.</summary>
        System.Threading.Tasks.Task<Response> TeacherAnswerAsync(int questionId, string description);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<PagedVM<TeacherQuestionVM>> TeacherQuestionsAsync(int page, int pageSize)
        {
            return await _httpClient.GetFromJsonAsync<PagedVM<TeacherQuestionVM>>(
                $"api/Teacher/Questions?page={page}&pageSize={pageSize}")
                ?? new PagedVM<TeacherQuestionVM>();
        }

        public virtual async System.Threading.Tasks.Task<PagedVM<TeacherCommentVM>> TeacherCommentsAsync(int page, int pageSize)
        {
            return await _httpClient.GetFromJsonAsync<PagedVM<TeacherCommentVM>>(
                $"api/Teacher/Comments?page={page}&pageSize={pageSize}")
                ?? new PagedVM<TeacherCommentVM>();
        }

        public virtual async System.Threading.Tasks.Task<TeacherSalesVM> TeacherSalesAsync(int page, int pageSize)
        {
            return await _httpClient.GetFromJsonAsync<TeacherSalesVM>(
                $"api/Teacher/Sales?page={page}&pageSize={pageSize}")
                ?? new TeacherSalesVM();
        }

        public virtual async System.Threading.Tasks.Task<TeacherQuestionDetailVM> TeacherQuestionDetailAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<TeacherQuestionDetailVM>($"api/QuestionCourse/{id}");
        }

        public virtual async System.Threading.Tasks.Task<Response> TeacherAnswerAsync(int questionId, string description)
        {
            var body = new CreateAnswerQuestionDto
            {
                QuestionCourseId = questionId,
                Description = description
            };

            var response = await _httpClient.PostAsJsonAsync("api/AnswerQuestion", body);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
