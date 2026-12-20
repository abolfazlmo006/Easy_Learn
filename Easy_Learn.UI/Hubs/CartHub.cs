using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using Microsoft.AspNetCore.Authorization;

namespace Easy_Learn.UI.Hubs
{
    [Authorize]
    public class CartHub : Hub
    {
        private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";
        private readonly IClient _client;
        private readonly ITokenStore _tokenStore;
        private readonly ICartBadgeService? _cartBadgeService;

        public CartHub(IClient client, ITokenStore tokenStore, ICartBadgeService? cartBadgeService = null)
        {
            _client = client;
            _tokenStore = tokenStore;
            _cartBadgeService = cartBadgeService;
        }

        // Same source as BearerTokenHandler: the guard and the outgoing header
        // can never disagree about whether a session token exists.
        private string? AccessToken => _tokenStore.Get();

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
