global using Microsoft.AspNetCore.SignalR;
using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using System.Net.Http.Headers;

namespace Easy_Learn.UI.Hubs
{
    public class CommentHub : Hub
    {
        private readonly IClient _client;
        public CommentHub(IClient client, IMapper mapper)
        {
            _client = client;
        }

        public async Task CreateComment(string token,string comment , bool Private,int Id)
        {
            var map = new CreateCommentDto()
            {
                Title = comment,
                Private = Private
            };
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                     new AuthenticationHeaderValue("Bearer",token);
            try
            {
                var apiresponse = await _client.CommentPOSTAsync(Id, map, Context.ConnectionAborted);
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateComment", apiresponse.SuccessFul, apiresponse.Message, apiresponse.Errors);
            }
            catch (ApiException ex)
            {
                var response = ex.ToResponse();
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateComment", false, response.Message, response.Errors);
            }
        }

        public async Task UpdateComment(string token,string comment, int Id)
        {
            var map = new UpdateCommentDto()
            {
                Title = comment
            };
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                var apiresponse = await _client.CommentPUTAsync(Id, map, Context.ConnectionAborted);
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseUpdateComment", apiresponse.SuccessFul, apiresponse.Message, apiresponse.Errors);
            }
            catch (ApiException ex)
            {
                var response = ex.ToResponse();
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseUpdateComment", false, response.Message, response.Errors);
            }
        }

        public async Task EditComment(string token, int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var comment = (await _client.GetByUserAsync(Context.ConnectionAborted)).FirstOrDefault(o => o.Id == Id);
            if (comment == null)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseEditComment", "", Id);
                return;
            }

            await Clients.Client(Context.ConnectionId).SendAsync("ResponseEditComment", comment.Title, comment.Id);
        }

        public async Task DeleteComment(string token, int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                await _client.CommentDELETEAsync(Id, Context.ConnectionAborted);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteCommentError", ex.ToUserMessage());
                return;
            }

            await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteComment");
        }

        public async Task AddReply(string token, string title, int commentId)
        {
            var dto = new CreateCommentReplyDto { Title = title, CommentId = commentId };
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                var response = await _client.ReplyPOSTAsync(dto, Context.ConnectionAborted);
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReply", response.SuccessFul, response.Message, response.Errors);
            }
            catch (ApiException ex)
            {
                var response = ex.ToResponse();
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReply", false, response.Message, response.Errors);
            }
        }

        public async Task DeleteReply(string token, int replyId)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                await _client.ReplyDELETEAsync(replyId, Context.ConnectionAborted);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteReplyError", ex.ToUserMessage());
                return;
            }
            await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteReply");
        }

        public async Task AddReaction(string token, int commentId, bool isLike)
        {
            var dto = new CreateCommentReactionDto { CommentId = commentId, IsLike = isLike };
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            try
            {
                var response = await _client.ReactionPOSTAsync(dto, Context.ConnectionAborted);
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReaction", response.SuccessFul, response.Message, commentId, isLike);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReaction", false, ex.ToUserMessage(), commentId, isLike);
            }
        }

        public async Task AddToCart(string token, int Id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var apiresponse = await _client.OrderDetailPOSTAsync(Id, Context.ConnectionAborted);
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", apiresponse.SuccessFul, apiresponse.Message);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", false, ex.ToUserMessage());
            }
        }
    }
}
