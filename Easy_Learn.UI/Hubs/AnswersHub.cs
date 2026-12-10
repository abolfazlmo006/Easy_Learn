using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Authorization;

namespace Easy_Learn.UI.Hubs
{
    [Authorize]
    public class AnswersHub : Hub
    {
        private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";
        private readonly IClient _client;
        private readonly ITokenStore _tokenStore;

        public AnswersHub(IClient client, ITokenStore tokenStore)
        {
            _client = client;
            _tokenStore = tokenStore;
        }

        // Same source as BearerTokenHandler: the guard and the outgoing header
        // can never disagree about whether a session token exists.
        private string? AccessToken => _tokenStore.Get();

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
