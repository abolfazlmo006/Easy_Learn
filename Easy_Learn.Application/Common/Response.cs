namespace Easy_Learn.Application.Common
{
    /// <summary>
    /// Why a <see cref="Response"/> failed, so API controllers can pick the HTTP status:
    /// a stale write is 409, everything else the user can correct is 400.
    /// </summary>
    public enum ResponseErrorType
    {
        None = 0,
        Validation = 1,
        Concurrency = 2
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
    public class LoginResponse:Response
    {
        public string? FullName { get; set; }
    }
}
