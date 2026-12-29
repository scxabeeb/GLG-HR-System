using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Xunit;

public class EnrollmentMonitorTests
{
    [Theory]
    [InlineData(null, false, false, "queued")]
    [InlineData(null, true, false, "waiting-user")]
    [InlineData(null, false, true, "expired")]
    [InlineData(null, true, true, "expired")]
    [InlineData(0, true, false, "acknowledged")]
    [InlineData(0, true, true, "acknowledged")]
    [InlineData(-1003, true, false, "failed")]
    public void CommandDeliveryNeverClaimsVerifiedCapture(int? result, bool sent, bool expired, string expected)
    {
        var now = new DateTime(2026, 12, 29, 9, 0, 0, DateTimeKind.Utc);
        var command = new ZkDeviceCommand { Result = result, SentUtc = sent ? now.AddSeconds(-10) : null,
            ExpiresUtc = expired ? now.AddSeconds(-1) : now.AddMinutes(3) };
        Assert.Equal(expected, EnrollmentMonitor.Stage(command, now));
    }
}
