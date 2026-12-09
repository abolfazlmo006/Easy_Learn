namespace Easy_Learn.Domain.Enums
{
    /// <summary>
    /// Moderation/publication state of a course. Persisted as its name (string)
    /// so the existing nvarchar column and stored values stay unchanged.
    /// </summary>
    public enum CourseStatus
    {
        Draft = 0,
        Pending = 1,
        Approved = 2,
        Rejected = 3
    }

    public static class CourseStatusExtensions
    {
        /// <summary>
        /// Converts a free-form legacy string to a <see cref="CourseStatus"/> without throwing.
        /// Unknown or empty values fall back to <paramref name="fallback"/> (Pending by default).
        /// </summary>
        public static CourseStatus FromString(string? value, CourseStatus fallback = CourseStatus.Pending)
        {
            if (Enum.TryParse<CourseStatus>(value?.Trim(), ignoreCase: true, out var status)
                && Enum.IsDefined(status))
            {
                return status;
            }

            return fallback;
        }
    }
}
