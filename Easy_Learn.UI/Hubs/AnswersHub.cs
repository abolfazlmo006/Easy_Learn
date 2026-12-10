using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using System.Net.Http.Headers;

namespace Easy_Learn.UI.Hubs
{
    public class AnswersHub : Hub
    {
        private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";
        private readonly IClient _client;

        public AnswersHub(IClient client)
        {
            _client = client;
        }

        private string? AccessToken => Context.GetHttpContext()?.GetAccessToken();

        public async Task CreateAnswer(string answer, int questionId)
        {
            var map = new CreateAnswerQuestionDto
            {
                Description = answer,
                QuestionCourseId = questionId
            };
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateAnswer", false, SessionExpiredMessage, (IEnumerable<string>?)null);
                return;
            }
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                var apiresponse = await _client.AnswerQuestionPOSTAsync(map, Context.ConnectionAborted);

                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateAnswer", apiresponse.SuccessFul, apiresponse.Message, apiresponse.Errors);

                if (apiresponse.SuccessFul)
                {
                    var a = await _client.QuestionCourseGETAsync(questionId, Context.ConnectionAborted);
                    var answer_last = a.AnswerQuestions.LastOrDefault();

                    await Clients.All.SendAsync("ResponseAllCreateAnswer", answer_last.Description, answer_last.Full_Name, answer_last.Id, answer_last.CreatedTime);

                }
            }
            catch (ApiException ex)
            {
                var response = ex.ToResponse();
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateAnswer", false, response.Message, response.Errors);
            }
        }

        public async Task DeleteAnswer(int answerId)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteAnswerError", SessionExpiredMessage);
                return;
            }
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                await _client.AnswerQuestionDELETEAsync(answerId, Context.ConnectionAborted);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteAnswerError", ex.ToUserMessage());
                return;
            }

            await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteAnswer");

            await Clients.All.SendAsync("ResponseAllDeleteAnswer", answerId);

        }
    }
}
