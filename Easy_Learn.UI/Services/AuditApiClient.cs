using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// کلاینت سبک برای خواندن لاگ‌های کاربری از API — مستقل از ServiceClient تولیدشده (NSwag)
    /// </summary>
    public interface IAuditApiClient
    {
        Task<PagedVM<AuditLogVM>> GetLogsAsync(string jwt, int page, int pageSize, string type = null, string user = null, int range = 0, string q = null);
        Task<AuditLogVM> GetLogByIdAsync(string jwt, long id);
    }

    public class AuditApiClient : IAuditApiClient
    {
        private readonly IClient _client;

        public AuditApiClient(IClient client)
        {
            _client = client;
        }

        public async Task<PagedVM<AuditLogVM>> GetLogsAsync(string jwt, int page, int pageSize, string type = null, string user = null, int range = 0, string q = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", jwt);

            // ساخت query string با فقط پارامترهای پرشده
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(type)) qs.Add($"type={Uri.EscapeDataString(type)}");
            if (!string.IsNullOrWhiteSpace(user)) qs.Add($"user={Uri.EscapeDataString(user)}");
            if (range > 0) qs.Add($"range={range}");
            if (!string.IsNullOrWhiteSpace(q)) qs.Add($"q={Uri.EscapeDataString(q)}");

            var result = await _client.HttpClient.GetFromJsonAsync<PagedVM<AuditLogVM>>(
                $"api/Audit/Logs?{string.Join("&", qs)}");

            return result ?? new PagedVM<AuditLogVM>();
        }
        
        public async Task<AuditLogVM> GetLogByIdAsync(string jwt, long id)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", jwt);

            return await _client.HttpClient.GetFromJsonAsync<AuditLogVM>($"api/Audit/Log/{id}");
        }
    }
}
