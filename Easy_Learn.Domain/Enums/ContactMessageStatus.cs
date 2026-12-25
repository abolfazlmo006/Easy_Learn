namespace Easy_Learn.Domain.Enums
{
    /// <summary>
    /// Processing state of a public contact form message. Persisted as its name (string).
    /// </summary>
    public enum ContactMessageStatus
    {
        New = 0,
        Read = 1,
        Replied = 2
    }

    public static class ContactMessageStatusExtensions
    {
        /// <summary>
        /// Converts a stored string to a <see cref="ContactMessageStatus"/> without throwing.
        /// Unknown, empty or NULL values fall back to <see cref="ContactMessageStatus.New"/>.
        /// </summary>
        public static ContactMessageStatus FromString(string? value)
        {
            return TryParseFilter(value, out var status) ? status : ContactMessageStatus.New;
        }

        /// <summary>
        /// Strictly parses a filter or command string into a <see cref="ContactMessageStatus"/>.
        /// Rejects numeric strings so only canonical enum names are accepted.
        /// </summary>
        public static bool TryParseFilter(string? value, out ContactMessageStatus status)
        {
            status = ContactMessageStatus.New;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var trimmed = value.Trim();
            if (int.TryParse(trimmed, out _))
            {
                return false;
            }

            if (Enum.TryParse<ContactMessageStatus>(trimmed, ignoreCase: true, out var parsed)
                && Enum.IsDefined(parsed))
            {
                status = parsed;
                return true;
            }

            return false;
        }
    }
}
