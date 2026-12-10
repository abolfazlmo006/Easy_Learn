using Easy_Learn.UI.Contracts;
using System.Net.Http.Headers;

namespace Easy_Learn.UI.Services.Base
{
    public class BaseHttpService
    {
        private readonly ITokenStore _tokenStore;
        private readonly IClient _client;

        public BaseHttpService(IClient client, ITokenStore tokenStore)
        {
            _client = client;
            _tokenStore = tokenStore;
        }

        protected Response<Guid> ConvertApiExceptions<Guid>(ApiException ex)
        {
            if (ex.StatusCode == 400)
            {
                return new Response<Guid> { Errors = ex.Response, Success = false, Massage = "error" };
            }
            else if (ex.StatusCode == 404)
            {
                return new Response<Guid> { Success = false, Massage = "Not Found" };
            }
            else
            {
                return new Response<Guid> { Success = false, Massage = "Error" };
            }
        }
        protected void AddBearerToken()
        {
            var token = _tokenStore.Get();
            if (!string.IsNullOrEmpty(token))
            {
                _client.HttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
    }
}
