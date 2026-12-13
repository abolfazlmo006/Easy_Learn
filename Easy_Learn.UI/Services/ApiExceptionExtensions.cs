using Easy_Learn.UI.Services.Base;
using Newtonsoft.Json;

namespace Easy_Learn.UI.Services
{
    /// <summary>
    /// Turns an <see cref="ApiException"/> from the generated client into a message the
    /// user can act on. The API answers 401/403/404/409/422/500 with the standard
    /// Response body, so the message and errors come from that body when present.
    /// </summary>
    public static class ApiExceptionExtensions
    {
        public static string ToUserMessage(this ApiException exception)
        {
            var response = TryParse(exception.Response);
            if (response?.Errors is { Count: > 0 })
            {
                return string.Join(" | ", response.Errors);
            }

            if (!string.IsNullOrWhiteSpace(response?.Message))
            {
                return response.Message;
            }

            // ASP.NET Core's automatic model validation answers with ProblemDetails
            // (e.g. an implicit "required" error), not the Response envelope.
            var problem = TryParseProblem(exception.Response);
            if (problem?.Errors is { Count: > 0 })
            {
                return string.Join(" | ", problem.Errors.Values.SelectMany(errors => errors));
            }

            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return problem.Detail;
            }

            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return problem.Title;
            }

            if (exception.StatusCode == 409)
            {
                return "اطلاعات این بخش توسط کاربر دیگری تغییر کرده است؛ لطفاً صفحه را دوباره بارگذاری کرده و مجدداً تلاش کنید";
            }

            return exception.StatusCode switch
            {
                401 => "نام کاربری یا رمز عبور اشتباه است",
                403 => "شما اجازه انجام این عملیات را ندارید",
                404 => "مورد درخواستی یافت نشد",
                422 => "اطلاعات ورودی معتبر نیست",
                500 => "خطای غیرمنتظره‌ای در سرور رخ داد؛ لطفاً دوباره تلاش کنید",
                _ => "عملیات با خطا مواجه شد"
            };
        }

        /// <summary>Reads the API's standard error body, or an empty one for a non-JSON error.</summary>
        public static Response ToResponse(this ApiException exception)
        {
            var response = TryParse(exception.Response) ?? new Response();
            if (string.IsNullOrWhiteSpace(response.Message))
            {
                response.Message = exception.ToUserMessage();
            }
            response.SuccessFul = false;
            return response;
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

        private sealed class ProblemDetailsBody
        {
            [JsonProperty("title")]
            public string? Title { get; set; }

            [JsonProperty("detail")]
            public string? Detail { get; set; }

            [JsonProperty("errors")]
            public Dictionary<string, string[]>? Errors { get; set; }
        }

        private static ProblemDetailsBody? TryParseProblem(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<ProblemDetailsBody>(json);
            }
            catch
            {
                return null;
            }
        }
    }
}
