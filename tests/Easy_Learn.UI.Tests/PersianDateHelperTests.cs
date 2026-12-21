using Easy_Learn.UI.Helpers;

namespace Easy_Learn.UI.Tests;

public class PersianDateHelperTests
{
    [Fact]
    public void ToJalaliDate_ConvertsKnownUtcDateToTehranJalali()
    {
        var utc = new DateTimeOffset(2026, 3, 21, 10, 0, 0, TimeSpan.Zero); // 1405/01/01
        Assert.Equal("1405/01/01", PersianDateHelper.ToJalaliDate(utc));
    }

    [Fact]
    public void ToJalaliDateTime_FormatsDateAndTehranTime()
    {
        // UTC 10:50 -> Tehran (UTC+03:30) 14:20
        var utc = new DateTimeOffset(2026, 12, 21, 10, 50, 0, TimeSpan.Zero);
        Assert.Equal("1405/09/30 - 14:20", PersianDateHelper.ToJalaliDateTime(utc));
    }

    [Fact]
    public void ToRelativePersian_ReturnsExpectedBuckets()
    {
        var now = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal("همین حالا", PersianDateHelper.ToRelativePersian(now.AddSeconds(-20), now));
        Assert.Equal("5 دقیقه پیش", PersianDateHelper.ToRelativePersian(now.AddMinutes(-5), now));
        Assert.Equal("3 ساعت پیش", PersianDateHelper.ToRelativePersian(now.AddHours(-3), now));
        Assert.Equal("2 روز پیش", PersianDateHelper.ToRelativePersian(now.AddDays(-2), now));
    }

    [Fact]
    public void ToRelativePersian_ForOlderDate_ReturnsJalaliDate()
    {
        var now = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var older = new DateTimeOffset(2026, 3, 21, 10, 0, 0, TimeSpan.Zero);
        Assert.Equal("1405/01/01", PersianDateHelper.ToRelativePersian(older, now));
    }

    [Fact]
    public void GetTehranGreeting_ReturnsGreetingAndIcon()
    {
        // UTC 06:00 -> Tehran 09:30 (morning)
        var morning = PersianDateHelper.GetTehranGreeting(new DateTimeOffset(2026, 12, 21, 6, 0, 0, TimeSpan.Zero));
        Assert.False(string.IsNullOrWhiteSpace(morning.Greeting));
        Assert.False(string.IsNullOrWhiteSpace(morning.Icon));

        // UTC 18:00 -> Tehran 21:30 (night)
        var night = PersianDateHelper.GetTehranGreeting(new DateTimeOffset(2026, 12, 21, 18, 0, 0, TimeSpan.Zero));
        Assert.False(string.IsNullOrWhiteSpace(night.Greeting));
        Assert.NotEqual(morning.Greeting, night.Greeting);
    }
}
