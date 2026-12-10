using Easy_Learn.UI.Services;
using Easy_Learn.UI.Services.Base;
using System.Net.Http.Headers;

namespace Easy_Learn.UI.Hubs
{
    public class CartHub : Hub
    {
        private const string SessionExpiredMessage = "نشست شما منقضی شده است. لطفاً دوباره وارد شوید.";
        private readonly IClient _client;

        public CartHub(IClient client)
        {
            _client = client;
        }

        private string? AccessToken => Context.GetHttpContext()?.GetAccessToken();

        public async Task AddToCart(int Id)
        {
            var token = AccessToken;
            if (string.IsNullOrEmpty(token))
            {
                await Clients.Client(Context.ConnectionId).SendAsync("ResponseAddToCart", false, SessionExpiredMessage);
                return;
            }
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
