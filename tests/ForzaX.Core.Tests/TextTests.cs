using ForzaX.Core.Text;

namespace ForzaX.Core.Tests;

public class TextTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 21, 0, 0, TimeSpan.FromHours(3));

    [Theory]
    [InlineData(0, "az önce")]
    [InlineData(30, "az önce")]
    [InlineData(90, "1 dk önce")]
    [InlineData(60 * 60 * 5, "5 sa önce")]
    [InlineData(60 * 60 * 24 * 3, "3 gün önce")]
    public void Formats_relative_time(int secondsAgo, string expected)
    {
        Assert.Equal(expected, TimeAgo.Format(Now.AddSeconds(-secondsAgo), Now));
    }

    [Fact]
    public void Formats_countdown()
    {
        Assert.StartsWith("2 gün", TimeAgo.Countdown(Now.AddDays(2).AddHours(3), Now));
        Assert.StartsWith("4 sa", TimeAgo.Countdown(Now.AddHours(4).AddMinutes(5), Now));
        Assert.StartsWith("18 dk", TimeAgo.Countdown(Now.AddMinutes(18).AddSeconds(5), Now));
        Assert.Equal("Başladı", TimeAgo.Countdown(Now.AddMinutes(-1), Now));
    }

    [Fact]
    public void Turkish_lower_handles_dotted_i()
    {
        Assert.Equal("istanbul", TurkishText.Lower("İstanbul"));
        Assert.True(TurkishText.ContainsIgnoreCase("GALATASARAY'DAN HAMLE", "galatasaray"));
    }
}
