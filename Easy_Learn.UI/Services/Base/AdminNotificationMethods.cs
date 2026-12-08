using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Send a notification to all users or to one role.</summary>
        System.Threading.Tasks.Task<Response> AdminBroadcastNotificationAsync(BroadcastNotificationVM dto);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<Response> AdminBroadcastNotificationAsync(BroadcastNotificationVM dto)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Admin/Notification/Broadcast", dto);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
