using Easy_Learn.UI.Services.Base;
using Newtonsoft.Json;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Turns an <see cref="ApiException"/> from the generated client into a message the
    /// user can act on. The API answers 409 for a stale write and 400 for correctable
    /// validation errors, both with the standard Response body.
    /// </summary>
    public static class ApiExceptionExtensions
    {
        public static string ToUserMessage(this ApiException exception)
        {
            if (exception.StatusCode == 409)
            {
                return "اطلاعات این بخش توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و مجدداً تلاش کنید";
            }

            var response = TryParse(exception.Response);
            if (response?.Errors is { Count: > 0 })
            {
                return string.Join(" | ", response.Errors);
            }

            return response?.Message ?? "عملیات با خطا مواجه شد";
        }

        private static Response? TryParse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<Response>(json);
            }
            catch
            {
                // A non-JSON error body must never hide the original failure.
                return null;
            }
        }
    }
}
