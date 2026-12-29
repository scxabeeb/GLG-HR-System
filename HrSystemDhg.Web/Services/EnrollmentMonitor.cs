using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HrSystemDhg.Web.Services;

public static class EnrollmentMonitor
{
    public sealed record Panel(string Url);
    public static string Stage(ZkDeviceCommand command, DateTime now) => command.Result.HasValue
        ? command.Result == 0 ? "acknowledged" : "failed"
        : command.ExpiresUtc <= now ? "expired" : command.SentUtc.HasValue ? "waiting-user" : "queued";

    public static async Task<object[]> ReadAsync(HrDbContext db, int? deviceId, int? employeeId)
    {
        var query = from command in db.ZkDeviceCommands.AsNoTracking()
                    join employee in db.Employees on command.Pin equals employee.ZkPin
                    join device in db.ZkDevices on command.DeviceId equals device.Id
                    where (command.FingerSlot != null || command.BiometricType != null)
                        && command.Serial == device.PushSerial && command.Address == device.PushAddress
                        && (!deviceId.HasValue || device.Id == deviceId)
                        && (!employeeId.HasValue || employee.Id == employeeId)
                    orderby command.Id descending
                    select new { Command = command, Employee = employee.FullName, Device = device.Name };
        var rows = await query.Take(8).ToListAsync();
        var now = DateTime.UtcNow;
        return rows.Select(row => (object)new {
            id = row.Command.Id, employee = row.Employee, device = row.Device, pin = row.Command.Pin,
            method = ZkEmployeeCommands.Label(row.Command), stage = Stage(row.Command, now),
            deletion = row.Command.DeleteTemplate,
            message = ZkEmployeeCommands.Status(row.Command),
            remaining = Math.Max(0, (int)Math.Ceiling((row.Command.ExpiresUtc - now).TotalSeconds)),
            result = row.Command.Result
        }).ToArray();
    }
}
