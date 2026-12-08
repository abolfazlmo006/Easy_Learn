using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.UserVM;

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

        /// <summary>User details with roles and lock state</summary>
        System.Threading.Tasks.Task<GetUserDetailVM> UserManagementGetByIdAsync(string userId);

        /// <summary>Replace the user roles</summary>
        System.Threading.Tasks.Task<Response> UpdateUserRolesAsync(UpdateUserRolesVM dto);

        /// <summary>Lock or unlock the account</summary>
        System.Threading.Tasks.Task<Response> ToggleUserLockAsync(string userId);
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

        public virtual async System.Threading.Tasks.Task<GetUserDetailVM> UserManagementGetByIdAsync(string userId)
        {
            if (userId == null)
                throw new System.ArgumentNullException("userId");

            return await _httpClient.GetFromJsonAsync<GetUserDetailVM>(
                $"api/UserManagement/{Uri.EscapeDataString(userId)}");
        }

        public virtual async System.Threading.Tasks.Task<Response> UpdateUserRolesAsync(UpdateUserRolesVM dto)
        {
            var response = await _httpClient.PutAsJsonAsync("api/UserManagement/Roles", dto);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }

        public virtual async System.Threading.Tasks.Task<Response> ToggleUserLockAsync(string userId)
        {
            if (userId == null)
                throw new System.ArgumentNullException("userId");

            var response = await _httpClient.PutAsync(
                $"api/UserManagement/ToggleLock/{Uri.EscapeDataString(userId)}", content: null);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
