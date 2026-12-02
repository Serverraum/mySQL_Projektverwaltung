using mySQL_Projektverwaltung;
using mySQL_Projektverwaltung.Tab_Search;
using Xunit;

namespace mySQL_Projektverwaltung.Tests
{
    public class DateUtilTests
    {
        [Fact]
        public void TryToIso8601_ConvertsIsoInput()
        {
            Assert.True(DateUtil.TryToIso8601("2024-03-12T00:00:00", out string iso));
            Assert.Equal("2024-03-12T00:00:00", iso);
        }

        [Theory]
        [InlineData("")]
        [InlineData("kein Datum")]
        [InlineData(null)]
        public void TryToIso8601_RejectsInvalidInput(string text)
        {
            Assert.False(DateUtil.TryToIso8601(text, out string iso));
            Assert.Equal("", iso);
        }
    }

    public class RichTextStripperTests
    {
        [Fact]
        public void Strip_ReturnsPlainText()
        {
            string rtf = @"{\rtf1\ansi{\fonttbl{\f0 Arial;}}\f0 Hallo Welt\par}";
            Assert.Contains("Hallo Welt", RichTextStripper.StripRichTextFormat(rtf));
        }

        [Fact]
        public void Strip_NullStaysNull()
        {
            Assert.Null(RichTextStripper.StripRichTextFormat(null));
        }
    }
}
