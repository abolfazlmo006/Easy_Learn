using System.Globalization;

namespace Easy_Learn.UI.Helpers;

public static class PersianDateHelper
{
    private static readonly PersianCalendar Calendar = new();
    private static readonly TimeZoneInfo TehranTimeZone = ResolveTehranTimeZone();

    private static TimeZoneInfo ResolveTehranTimeZone()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone(
            "Tehran",
            TimeSpan.FromMinutes(210),
            "Tehran Standard Time",
            "Tehran Standard Time");
    }

    private static DateTimeOffset ToTehran(DateTimeOffset dt) =>
        TimeZoneInfo.ConvertTime(dt, TehranTimeZone);

    public static string ToJalaliDate(DateTimeOffset dt)
    {
        var tehran = ToTehran(dt).DateTime;
        var year = Calendar.GetYear(tehran);
        var month = Calendar.GetMonth(tehran);
        var day = Calendar.GetDayOfMonth(tehran);
        return $"{year:0000}/{month:00}/{day:00}";
    }

    public static string ToJalaliDateTime(DateTimeOffset dt)
    {
        var tehran = ToTehran(dt).DateTime;
        var year = Calendar.GetYear(tehran);
        var month = Calendar.GetMonth(tehran);
        var day = Calendar.GetDayOfMonth(tehran);
        return $"{year:0000}/{month:00}/{day:00} - {tehran.Hour:00}:{tehran.Minute:00}";
    }

    public static string ToRelativePersian(DateTimeOffset dt, DateTimeOffset? now = null)
    {
        var reference = now ?? DateTimeOffset.UtcNow;
        var diff = reference - dt;

        if (diff.TotalSeconds < 60)
            return "همین حالا";

        if (diff.TotalMinutes < 60)
            return $"{(int)diff.TotalMinutes} دقیقه پیش";

        if (diff.TotalHours < 24)
            return $"{(int)diff.TotalHours} ساعت پیش";

        if (diff.TotalDays < 30)
            return $"{(int)diff.TotalDays} روز پیش";

        return ToJalaliDate(dt);
    }

    public static (string Greeting, string Icon) GetTehranGreeting(DateTimeOffset? now = null)
    {
        var tehran = ToTehran(now ?? DateTimeOffset.UtcNow);
        return tehran.Hour switch
        {
            >= 5 and < 12 => ("صبح بخیر", "fa-solid fa-sun"),
            >= 12 and < 17 => ("ظهر بخیر", "fa-solid fa-cloud-sun"),
            >= 17 and < 21 => ("عصر بخیر", "fa-solid fa-cloud-moon"),
            _ => ("شب بخیر", "fa-solid fa-moon")
        };
    }
}
