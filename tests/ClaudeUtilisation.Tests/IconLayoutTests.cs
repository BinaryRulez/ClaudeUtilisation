using ClaudeUtilisation.Core;
using Xunit;

namespace ClaudeUtilisation.Tests
{
    public class IconLayoutTests
    {
        [Theory]
        [InlineData(16, 3, 4, 4, 3)]
        [InlineData(20, 4, 5, 5, 4)]
        [InlineData(24, 5, 6, 6, 5)]
        [InlineData(32, 6, 9, 9, 6)]
        public void ColumnsAreSymmetricWithTwoPixelSeparator(int width, int time, int session, int week, int weekTime)
        {
            var l = IconLayout.Compute(width);
            Assert.Equal(time, l.SessionTimeWidth);
            Assert.Equal(session, l.SessionGaugeWidth);
            Assert.Equal(2, l.B3 - l.B2);
            Assert.Equal(week, l.WeekGaugeWidth);
            Assert.Equal(weekTime, l.WeekTimeWidth);
            Assert.Equal(width, l.SessionTimeWidth + l.SessionGaugeWidth + 2 + l.WeekGaugeWidth + l.WeekTimeWidth);
        }

        [Fact]
        public void SmallPositiveUsageShowsAtLeastOnePixel()
        {
            Assert.Equal(1, IconLayout.Fill(16, 0.01, true));
            Assert.Equal(0, IconLayout.Fill(16, 0.01, false));
            Assert.Equal(0, IconLayout.Fill(16, 0, true));
            Assert.Equal(16, IconLayout.Fill(16, 1.5, true));
        }
    }
}
