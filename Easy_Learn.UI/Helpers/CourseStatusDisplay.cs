namespace Easy_Learn.UI.Helpers
{
    /// <summary>
    /// Maps the API's course status enum names to Persian labels for the Razor views.
    /// The UI talks to the generated client and has no reference to the domain project.
    /// </summary>
    public static class CourseStatusDisplay
    {
        public static IReadOnlyList<(string Value, string Label)> Options { get; } = new[]
        {
            ("Draft", "پیش‌نویس"),
            ("Pending", "در انتظار تایید"),
            ("Approved", "تاییدشده"),
            ("Rejected", "ردشده")
        };

        public static string ToPersian(string? status)
        {
            foreach (var option in Options)
            {
                if (string.Equals(option.Value, status, StringComparison.OrdinalIgnoreCase))
                {
                    return option.Label;
                }
            }

            return "نامشخص";
        }
    }
}
