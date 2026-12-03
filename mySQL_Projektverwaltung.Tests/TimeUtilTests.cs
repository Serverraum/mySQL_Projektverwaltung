using mySQL_Projektverwaltung;
using System;
using System.Globalization;
using Xunit;

namespace mySQL_Projektverwaltung.Tests
{
    public class TimeUtilTests
    {
        [Theory]
        [InlineData("1,5", 1.5)]
        [InlineData("1.5", 1.5)]
        [InlineData("2", 2)]
        [InlineData("0", 0)]
        [InlineData("1:30", 1.5)]
        [InlineData("0:45", 0.75)]
        [InlineData("1h", 1)]
        [InlineData("1h30", 1.5)]
        [InlineData("1h 30m", 1.5)]
        [InlineData("2,5h", 2.5)]
        [InlineData("90m", 1.5)]
        [InlineData("20 min", 0.33)]
        [InlineData("  3  ", 3)]
        public void TryParseHours_AcceptsCommonForms(string text, double expected)
        {
            Assert.True(TimeUtil.TryParseHours(text, out decimal h));
            Assert.Equal((decimal)expected, h);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("abc")]
        [InlineData("-1")]
        [InlineData("1:75")]
        [InlineData("1h75m")]
        [InlineData("1000")]
        [InlineData("1,5,5")]
        public void TryParseHours_RejectsInvalidInput(string text)
        {
            Assert.False(TimeUtil.TryParseHours(text, out decimal h));
            Assert.Equal(0m, h);
        }

        [Fact]
        public void FormatHours_UsesAtMostTwoDecimals()
        {
            var de = new CultureInfo("de-DE");
            Assert.Equal("1,5", TimeUtil.FormatHours(1.5m, de));
            Assert.Equal("2", TimeUtil.FormatHours(2m, de));
            Assert.Equal("0,33", TimeUtil.FormatHours(0.333m, de));
        }

        [Fact]
        public void FormatElapsed_ShowsHoursBeyond24()
        {
            Assert.Equal("00:01:05", TimeUtil.FormatElapsed(TimeSpan.FromSeconds(65)));
            Assert.Equal("26:00:00", TimeUtil.FormatElapsed(TimeSpan.FromHours(26)));
        }

        [Fact]
        public void ElapsedToHours_RoundsAndHasMinimum()
        {
            Assert.Equal(0.5m, TimeUtil.ElapsedToHours(TimeSpan.FromMinutes(30)));
            Assert.Equal(0.01m, TimeUtil.ElapsedToHours(TimeSpan.FromSeconds(3)));
        }
    }
}
