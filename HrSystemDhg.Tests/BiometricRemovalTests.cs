using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using HrSystemDhg.Web.Pages.Admin;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using Xunit;

public class BiometricRemovalTests
{
    [Fact]
    public void AllFingerprintRemovalStillRequiresOneEmployeePin()
    {
        Assert.Equal("DATA DELETE FINGERTMP PIN=7", ZkEmployeeCommands.Payload(new() { Pin="7",BiometricType=1,DeleteTemplate=true }));
    }
    [Fact]
    public void FingerprintDeletionAlwaysNamesOnePinAndSlot()
    {
        var command = new ZkDeviceCommand { Pin = "7", FingerSlot = 4, DeleteTemplate = true };
        Assert.Equal("DATA DELETE FINGERTMP PIN=7\tFID=4", ZkEmployeeCommands.Payload(command));
        Assert.Equal("Delete fingerprint slot 5", ZkEmployeeCommands.Label(command));
    }

    [Fact]
    public void FaceDeletionKeepsUserAndAttendance()
    {
        var command = new ZkDeviceCommand { Pin = "7", BiometricType = 2, DeleteTemplate = true, Result = 0 };
        Assert.Equal("DATA DELETE FACE PIN=7", ZkEmployeeCommands.Payload(command));
        Assert.Contains("acknowledged deletion", ZkEmployeeCommands.Status(command));
        Assert.DoesNotContain("enrollment NOT verified", ZkEmployeeCommands.Status(command));
    }

    [Theory]
    [InlineData("", 0, null)]
    [InlineData("*", 0, null)]
    [InlineData("7", -1, null)]
    [InlineData("7", 10, null)]
    [InlineData("7", null, null)]
    [InlineData("7", null, 9)]
    public void RejectsBroadOrUnsupportedDeletion(string pin, int? slot, int? type)
    {
        Assert.Throws<InvalidOperationException>(() => ZkEmployeeCommands.Payload(new() { Pin = pin, FingerSlot = slot, BiometricType = type, DeleteTemplate = true }));
    }

    [Fact]
    public async Task HrCannotDeleteBiometrics()
    {
        var page = new DevicesModel(null!, null!) { PageContext = new PageContext { HttpContext = new DefaultHttpContext {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "HR") }, "test")) } } };
        Assert.IsType<ForbidResult>(await page.OnPostDeleteBiometricAsync(3, 5, "fingerprint", 0, "7", "Re-enroll employee", true));
    }
}
