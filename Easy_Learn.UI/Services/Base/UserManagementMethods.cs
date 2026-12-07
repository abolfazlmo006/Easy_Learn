using System.Net.Http.Json;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        System.Threading.Tasks.Task<PagedVM<GetUserDto>> UserManagementGetAsync(
            int page, int pageSize, string search, string role, string status);

        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        System.Threading.Tasks.Task<Response> ToggleConfirmPUTAsync(string userId);

        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        System.Threading.Tasks.Task<Response> UserManagementDELETEAsync(string userId);
    }

    public partial class Client : IClient
    {
        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        public virtual async System.Threading.Tasks.Task<PagedVM<GetUserDto>> UserManagementGetAsync(
            int page, int pageSize, string search, string role, string status)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(role)) qs.Add($"role={Uri.EscapeDataString(role)}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");

            var result = await _httpClient.GetFromJsonAsync<PagedVM<GetUserDto>>(
                $"api/UserManagement/Get?{string.Join("&", qs)}");

            return result ?? new PagedVM<GetUserDto>();
        }

        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        public virtual async System.Threading.Tasks.Task<Response> ToggleConfirmPUTAsync(string userId)
        {
            if (userId == null)
                throw new System.ArgumentNullException("userId");

            var response = await _httpClient.PutAsync(
                $"api/UserManagement/ToggleConfirm/{Uri.EscapeDataString(userId)}", content: null);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }

        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        public virtual async System.Threading.Tasks.Task<Response> UserManagementDELETEAsync(string userId)
        {
            if (userId == null)
                throw new System.ArgumentNullException("userId");

            var response = await _httpClient.DeleteAsync(
                $"api/UserManagement/{Uri.EscapeDataString(userId)}");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
