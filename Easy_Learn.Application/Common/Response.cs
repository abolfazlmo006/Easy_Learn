namespace Easy_Learn.Application.Common
{
    /// <summary>
    /// Why a <see cref="Response"/> failed, so API controllers can pick the HTTP status:
    /// a stale write or duplicate is 409, invalid input is 422, a missing resource is 404,
    /// a denied caller is 403 and a failed login is 401.
    /// </summary>
    public enum ResponseErrorType
    {
        None = 0,
        Validation = 1,
        Concurrency = 2,
        /// <summary>The caller is authenticated but not allowed to touch this resource (HTTP 403).</summary>
        Forbidden = 3,
        /// <summary>The requested resource does not exist (HTTP 404).</summary>
        NotFound = 4,
        /// <summary>Authentication failed or is missing (HTTP 401).</summary>
        Unauthorized = 5,
        /// <summary>The request conflicts with the current state, e.g. a duplicate (HTTP 409).</summary>
        Conflict = 6,
        /// <summary>An unclassified server-side failure (HTTP 500).</summary>
        Unexpected = 7,
        /// <summary>The caller is temporarily blocked, e.g. a locked-out account (HTTP 429).</summary>
        TooManyRequests = 8
    }

    public class Response
    {
        public List<string>? errors { get; set; }
        public string Message { get; set; }
        public bool SuccessFul { get; set; }
        public string? Data { get; set; }

        /// <summary>Set when <see cref="SuccessFul"/> is false; defaults to None.</summary>
        public ResponseErrorType ErrorType { get; set; }
    }
    public class LoginResponse : Response
    {
        public string? FullName { get; set; }

        /// <summary>
        /// Rotating refresh token. Returned on login and on every refresh; the UI keeps it in
        /// the server-side session and never in the auth cookie.
        /// </summary>
        public string? RefreshToken { get; set; }
    }
}
