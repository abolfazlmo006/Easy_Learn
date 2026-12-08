using System.Net.Http.Headers;
using System.Net.Http.Json;
using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Lightweight client for reading audit logs from the API - independent of the generated ServiceClient (NSwag)
    /// </summary>
    public interface IAuditApiClient
    {
        Task<PagedVM<AuditLogVM>> GetLogsAsync(string jwt, int page, int pageSize, string type = null, string user = null, int range = 0, string q = null);
        Task<AuditLogVM> GetLogByIdAsync(string jwt, long id);
        Task<string> ExportLogsAsync(string jwt, string type = null, string user = null, int range = 0, string q = null);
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

            // Build the query string with only the populated parameters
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

        public async Task<string> ExportLogsAsync(string jwt, string type = null, string user = null, int range = 0, string q = null)
        {
            _client.HttpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", jwt);

            var qs = new List<string>();
            if (!string.IsNullOrWhiteSpace(type)) qs.Add($"type={Uri.EscapeDataString(type)}");
            if (!string.IsNullOrWhiteSpace(user)) qs.Add($"user={Uri.EscapeDataString(user)}");
            if (range > 0) qs.Add($"range={range}");
            if (!string.IsNullOrWhiteSpace(q)) qs.Add($"q={Uri.EscapeDataString(q)}");

            return await _client.HttpClient.GetStringAsync($"api/Audit/Logs/Export?{string.Join("&", qs)}");
        }
    }
}
