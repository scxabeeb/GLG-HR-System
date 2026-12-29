using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Xunit;

public class RecordedCheckInStatusTests
{
    [Theory]
    [InlineData(6, 29, 59, "Outside check-in window")]
    [InlineData(6, 30, 0, "On time")]
    [InlineData(6, 40, 0, "On time")]
    [InlineData(6, 40, 1, "Late")]
    [InlineData(10, 30, 59, "Late")]
    [InlineData(10, 31, 0, "Outside check-in window")]
    [InlineData(11, 42, 4, "Outside check-in window")]
    public void ClassifiesFirstScanWithInclusiveWindowAndGrace(int hour, int minute, int second, string expected)
    {
        var rule = new WorkRule { UsePunchWindows = true, StartHour = 6, StartMinute = 30,
            GraceMinutes = 10, WorkingWeekdays = "6,0,1,2,3,4" };
        Assert.Equal(expected, AttendanceMinutes.RecordedCheckInStatus(rule, new DateTime(2026, 12, 29, hour, minute, second)));
    }

    [Fact]
    public void DoesNotMarkNonWorkingDayLate()
    {
        var rule = new WorkRule { WorkingWeekdays = "6,0,1,2,3,4" };
        Assert.Equal("Non-working day", AttendanceMinutes.RecordedCheckInStatus(rule, new DateTime(2027, 1, 1, 12, 0, 0)));
    }
}
