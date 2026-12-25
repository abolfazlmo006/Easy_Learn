using System.Net;
using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;
using Newtonsoft.Json;

namespace Easy_Learn.UI.Services.Base
{
    public class ContactSubmitRequestDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Website { get; set; }
    }

    public partial interface IClient
    {
        Task<Response> SubmitContactAsync(ContactSubmitRequestDto dto, CancellationToken ct = default);
        Task<PagedVM<AdminContactListVM>> AdminContactsAsync(int page, int pageSize, string? search, string? status, CancellationToken ct = default);
        Task<AdminContactDetailVM?> AdminContactDetailAsync(int id, CancellationToken ct = default);
        Task<Response> AdminUpdateContactStatusAsync(int id, string status, CancellationToken ct = default);
        Task<Response> AdminReplyContactAsync(int id, string replyMessage, CancellationToken ct = default);
        Task<Response> AdminDeleteContactAsync(int id, CancellationToken ct = default);
    }

    public partial class Client : IClient
    {
        public virtual async Task<Response> SubmitContactAsync(ContactSubmitRequestDto dto, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            using var response = await _httpClient.PostAsJsonAsync("api/Contact", dto, ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<Response>(json, _settings.Value) ?? new Response();
        }

        public virtual async Task<PagedVM<AdminContactListVM>> AdminContactsAsync(
            int page,
            int pageSize,
            string? search,
            string? status,
            CancellationToken ct = default)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");

            using var response = await _httpClient.GetAsync($"api/Admin/Contacts?{string.Join("&", qs)}", ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<PagedVM<AdminContactListVM>>(json, _settings.Value)
                ?? new PagedVM<AdminContactListVM>();
        }

        public virtual async Task<AdminContactDetailVM?> AdminContactDetailAsync(int id, CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync($"api/Admin/Contacts/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<AdminContactDetailVM>(json, _settings.Value);
        }

        public virtual async Task<Response> AdminUpdateContactStatusAsync(int id, string status, CancellationToken ct = default)
        {
            using var response = await _httpClient.PutAsJsonAsync($"api/Admin/Contacts/{id}/Status", new { Status = status }, ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<Response>(json, _settings.Value) ?? new Response();
        }

        public virtual async Task<Response> AdminReplyContactAsync(int id, string replyMessage, CancellationToken ct = default)
        {
            using var response = await _httpClient.PostAsJsonAsync($"api/Admin/Contacts/{id}/Reply", new { ReplyMessage = replyMessage }, ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<Response>(json, _settings.Value) ?? new Response();
        }

        public virtual async Task<Response> AdminDeleteContactAsync(int id, CancellationToken ct = default)
        {
            using var response = await _httpClient.DeleteAsync($"api/Admin/Contacts/{id}", ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<Response>(json, _settings.Value) ?? new Response();
        }
    }
}
