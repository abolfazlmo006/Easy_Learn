namespace Easy_Learn.Domain.Enums
{
    /// <summary>
    /// Review state of a "become a teacher" request. Persisted as its name (string).
    /// </summary>
    public enum RequestStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    public static class RequestStatusExtensions
    {
        /// <summary>
        /// Converts a stored/legacy string to a <see cref="RequestStatus"/> without throwing.
        /// Unknown, empty or NULL values fall back to <see cref="RequestStatus.Pending"/>.
        /// </summary>
        public static RequestStatus FromString(string? value)
        {
            if (Enum.TryParse<RequestStatus>(value?.Trim(), ignoreCase: true, out var status)
                && Enum.IsDefined(status))
            {
                return status;
            }

            return RequestStatus.Pending;
        }
    }
}
