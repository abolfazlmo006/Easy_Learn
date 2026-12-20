using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Authorization;

namespace Easy_Learn.UI.Hubs
{
    [Authorize]
    public class CommentHub : Hub
    {
        private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";
        private readonly IClient _client;
        private readonly ITokenStore _tokenStore;
        private readonly ICartBadgeService? _cartBadgeService;
        public CommentHub(IClient client, IMapper mapper, ITokenStore tokenStore, ICartBadgeService? cartBadgeService = null)
        {
            _client = client;
            _tokenStore = tokenStore;
            _cartBadgeService = cartBadgeService;
        }

        // Same source as BearerTokenHandler: the guard and the outgoing header
        // can never disagree about whether a session token exists.
        private string? AccessToken => _tokenStore.Get();

        public async Task CreateComment(string comment, bool Private, int Id)
        {
            var map = new CreateCommentDto()
            {
                Title = comment,
                Private = Private
            };
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseCreateComment", false, SessionExpiredMessage, (IEnumerable<string>?)null);
                return;
            }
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

        public async Task UpdateComment(string comment, int Id)
        {
            var map = new UpdateCommentDto()
            {
                Title = comment
            };
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseUpdateComment", false, SessionExpiredMessage, (IEnumerable<string>?)null);
                return;
            }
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

        public async Task EditComment(int Id)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseEditComment", "", Id);
                return;
            }
            var comment = (await _client.GetByUserAsync(Context.ConnectionAborted)).FirstOrDefault(o => o.Id == Id);
            if (comment == null)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseEditComment", "", Id);
                return;
            }

            await Clients.Client(Context.ConnectionId).SendAsync("ResponseEditComment", comment.Title, comment.Id);
        }

        public async Task DeleteComment(int Id)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteCommentError", SessionExpiredMessage);
                return;
            }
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

        public async Task AddReply(string title, int commentId)
        {
            var dto = new CreateCommentReplyDto { Title = title, CommentId = commentId };
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReply", false, SessionExpiredMessage, (IEnumerable<string>?)null);
                return;
            }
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

        public async Task DeleteReply(int replyId)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseDeleteReplyError", SessionExpiredMessage);
                return;
            }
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

        public async Task AddReaction(int commentId, bool isLike)
        {
            var dto = new CreateCommentReactionDto { CommentId = commentId, IsLike = isLike };
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddReaction", false, SessionExpiredMessage, commentId, isLike);
                return;
            }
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

        public async Task AddToCart(int Id)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", false, SessionExpiredMessage);
                return;
            }
            try
            {
                var apiresponse = await _client.OrderDetailPOSTAsync(Id, Context.ConnectionAborted);
                if (apiresponse.SuccessFul && Context.User != null)
                {
                    _cartBadgeService?.Invalidate(Context.User);
                }
                var message = apiresponse.SuccessFul ? "دوره به سبد خرید اضافه شد" : apiresponse.Message;
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", apiresponse.SuccessFul, message);
            }
            catch (ApiException ex)
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", false, ex.ToUserMessage());
            }
        }
    }
}
