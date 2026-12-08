using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.TeacherVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Question inbox for the teacher's courses.</summary>
        System.Threading.Tasks.Task<List<TeacherQuestionVM>> TeacherQuestionsAsync();

        /// <summary>Comments on the teacher's courses.</summary>
        System.Threading.Tasks.Task<List<TeacherCommentVM>> TeacherCommentsAsync();

        /// <summary>Sales and revenue of the teacher's courses.</summary>
        System.Threading.Tasks.Task<TeacherSalesVM> TeacherSalesAsync();
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<List<TeacherQuestionVM>> TeacherQuestionsAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<TeacherQuestionVM>>("api/Teacher/Questions")
                ?? new List<TeacherQuestionVM>();
        }

        public virtual async System.Threading.Tasks.Task<List<TeacherCommentVM>> TeacherCommentsAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<TeacherCommentVM>>("api/Teacher/Comments")
                ?? new List<TeacherCommentVM>();
        }

        public virtual async System.Threading.Tasks.Task<TeacherSalesVM> TeacherSalesAsync()
        {
            return await _httpClient.GetFromJsonAsync<TeacherSalesVM>("api/Teacher/Sales")
                ?? new TeacherSalesVM();
        }
    }
}
