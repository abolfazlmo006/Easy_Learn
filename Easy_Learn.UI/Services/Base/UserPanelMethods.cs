using System.Net.Http.Json;
using Newtonsoft.Json;

namespace Easy_Learn.UI.Services.Base
{
    public class UserProfileDetailDto
    {
        public string Email { get; set; } = string.Empty;
        public string Full_Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Avatar { get; set; }
        public int UnreadNotificationCount { get; set; }
        public List<UserNotificationItemDto>? RecentNotifications { get; set; }
        public int CourseCount { get; set; }
        public int CommentCount { get; set; }
        public int QuestionCount { get; set; }
        public int AnswerCount { get; set; }
        public List<CourseListVM>? courses { get; set; }
        public List<GetQuestionCourseListVM>? questions { get; set; }
        public List<GetAnswerQuestionListVM>? answers { get; set; }
        public List<CommentsVM>? comments { get; set; }
    }

    public class UpdateProfileRequestDto
    {
        public string Full_Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Avatar { get; set; }
    }

    public class UserNotificationItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTimeOffset DateTime { get; set; }
        public bool IsRead { get; set; }
    }

    public partial interface IClient
    {
        Task<UserProfileDetailDto> GetUserProfileFullAsync(CancellationToken ct = default);
        Task<Response> UpdateUserProfileAsync(UpdateProfileRequestDto dto, CancellationToken ct = default);
        Task<List<UserNotificationItemDto>> GetUserNotificationsFullAsync(CancellationToken ct = default);
        Task MarkNotificationReadAsync(int id, CancellationToken ct = default);
        Task MarkAllNotificationsReadAsync(CancellationToken ct = default);
        Task DeleteNotificationAsync(int id, CancellationToken ct = default);
        Task<List<CourseListVM>> GetFavoriteCoursesAsync(CancellationToken ct = default);
    }

    public partial class Client : IClient
    {
        public virtual async Task<UserProfileDetailDto> GetUserProfileFullAsync(CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync("api/User/Profile", ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<UserProfileDetailDto>(json, _settings.Value)
                ?? new UserProfileDetailDto();
        }

        public virtual async Task<Response> UpdateUserProfileAsync(UpdateProfileRequestDto dto, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            using var response = await _httpClient.PutAsJsonAsync("api/User/Profile", dto, ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }

        public virtual async Task<List<UserNotificationItemDto>> GetUserNotificationsFullAsync(CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync("api/Notification/GetByUser", ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<List<UserNotificationItemDto>>(json, _settings.Value)
                ?? new List<UserNotificationItemDto>();
        }

        public virtual async Task MarkNotificationReadAsync(int id, CancellationToken ct = default)
        {
            using var response = await _httpClient.PutAsync($"api/Notification/{id}/Read", content: null, ct);
            await ReadResponseOrThrowAsync(response, ct);
        }

        public virtual async Task MarkAllNotificationsReadAsync(CancellationToken ct = default)
        {
            using var response = await _httpClient.PutAsync("api/Notification/ReadAll", content: null, ct);
            await ReadResponseOrThrowAsync(response, ct);
        }

        public virtual async Task DeleteNotificationAsync(int id, CancellationToken ct = default)
        {
            using var response = await _httpClient.DeleteAsync($"api/Notification/{id}", ct);
            await ReadResponseOrThrowAsync(response, ct);
        }

        public virtual async Task<List<CourseListVM>> GetFavoriteCoursesAsync(CancellationToken ct = default)
        {
            using var response = await _httpClient.GetAsync("api/Favorite/Courses", ct);
            var json = await ReadResponseOrThrowAsync(response, ct);
            return JsonConvert.DeserializeObject<List<CourseListVM>>(json, _settings.Value)
                ?? new List<CourseListVM>();
        }

        private static async Task<string> ReadResponseOrThrowAsync(HttpResponseMessage response, CancellationToken ct)
        {
            var body = response.Content == null
                ? string.Empty
                : await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                var headers = new Dictionary<string, IEnumerable<string>>();
                foreach (var header in response.Headers)
                {
                    headers[header.Key] = header.Value;
                }
                if (response.Content?.Headers != null)
                {
                    foreach (var header in response.Content.Headers)
                    {
                        headers[header.Key] = header.Value;
                    }
                }

                throw new ApiException(
                    $"The HTTP status code of the response was not expected ({(int)response.StatusCode}).",
                    (int)response.StatusCode,
                    body,
                    headers,
                    null);
            }

            return body;
        }
    }
}
