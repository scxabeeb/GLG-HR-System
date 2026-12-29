using System.Security.Cryptography;
using System.Text.Json;
using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HrSystemDhg.Web.Services;

public sealed class AttendanceHistoryReset(HrDbContext db, IWebHostEnvironment env)
{
    public sealed record Backup(Guid Id, string Actor, DateTime CreatedUtc, string Fingerprint, Dictionary<string, JsonElement> Tables);
    string Root => Path.Combine(env.ContentRootPath, "App_Data", "attendance-reset-backups");
    string PathFor(Guid id) => Path.Combine(Root, id.ToString("N") + ".json");
    public async Task<Dictionary<string, JsonElement>> SnapshotAsync()
    {
        var tables = new Dictionary<string, JsonElement>();
        async Task Add<T>(string name) where T : class => tables[name] = JsonSerializer.SerializeToElement(
            (await db.Set<T>().IgnoreQueryFilters().AsNoTracking().ToListAsync()).Select(x => JsonSerializer.SerializeToElement(x)).OrderBy(x => x.GetRawText()).ToArray());
        await Add<Employee>("Employees retained");
        await Add<AttendanceDay>("Daily attendance"); await Add<ZkPunch>("Raw punches");
        await Add<ZkPunchReview>("Clock reviews"); await Add<ZkDeviceCommand>("Enrollment and device commands");
        await Add<CorrectionRequest>("Attendance corrections"); await Add<OvertimeApproval>("Overtime approvals");
        return tables;
    }
    static string Hash(Dictionary<string, JsonElement> tables) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(tables)));
    public async Task<Backup> CreateAsync(string actor)
    {
        return await SaveBackupAsync(actor, await SnapshotAsync());
    }
    async Task<Backup> SaveBackupAsync(string actor, Dictionary<string, JsonElement> tables)
    {
        var backup = new Backup(Guid.NewGuid(), actor, DateTime.UtcNow, Hash(tables), tables);
        Directory.CreateDirectory(Root);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        await File.WriteAllBytesAsync(PathFor(backup.Id), JsonSerializer.SerializeToUtf8Bytes(backup));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(PathFor(backup.Id), UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return backup;
    }
    public async Task<Dictionary<string, JsonElement>> PayrollSnapshotAsync()
    {
        var tables = new Dictionary<string, JsonElement>();
        async Task Add<T>(string name) where T:class => tables[name]=JsonSerializer.SerializeToElement(
            (await db.Set<T>().IgnoreQueryFilters().AsNoTracking().ToListAsync()).Select(x=>JsonSerializer.SerializeToElement(x)).OrderBy(x=>x.GetRawText()).ToArray());
        await Add<Employee>("Employees retained"); await Add<SalaryVersion>("Registered salaries retained");
        await Add<PayrollPeriod>("Payroll runs"); await Add<PayrollLine>("Generated employee payroll lines");
        await Add<PayrollDeduction>("Generated deductions"); await Add<Payslip>("Payslips");
        tables["Payslip notifications"]=JsonSerializer.SerializeToElement(await db.OperationsNotifications.AsNoTracking().Where(n=>n.Kind==OperationsNoticeKind.PayslipPublished).OrderBy(n=>n.Id).ToListAsync());
        return tables;
    }
    public async Task<Backup> CreatePayrollBackupAsync(string actor)=>await SaveBackupAsync(actor,await PayrollSnapshotAsync());
    public async Task ResetPayrollAsync(Guid id,string actor)
    {
        var backup=await ReadAsync(id,actor)??throw new InvalidOperationException("Create a private payroll backup first.");
        if(!backup.Tables.ContainsKey("Payroll runs") || DateTime.UtcNow-backup.CreatedUtc>TimeSpan.FromMinutes(15)) throw new InvalidOperationException("Create a fresh payroll backup.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if(Hash(await PayrollSnapshotAsync())!=backup.Fingerprint)throw new InvalidOperationException("Payroll or employee records changed. Create a fresh backup and review the counts.");
        await db.OperationsNotifications.Where(n=>n.Kind==OperationsNoticeKind.PayslipPublished).ExecuteDeleteAsync();
        await db.PayrollDeductions.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.Payslips.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.PayrollLines.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.PayrollPeriods.IgnoreQueryFilters().ExecuteDeleteAsync();
        db.AuditLogs.Add(new(){Actor=actor,Action=$"Generated payroll reset; private backup {id:N}. Employees, registered salaries, accounts, attendance, leave and configuration retained."});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task<Backup?> ReadAsync(Guid id, string actor)
    {
        if (!File.Exists(PathFor(id))) return null;
        var backup = JsonSerializer.Deserialize<Backup>(await File.ReadAllBytesAsync(PathFor(id)));
        return backup?.Actor == actor ? backup : null;
    }
    public async Task ResetAsync(Guid id, string actor)
    {
        var backup = await ReadAsync(id, actor) ?? throw new InvalidOperationException("Create a private attendance backup first.");
        if (DateTime.UtcNow - backup.CreatedUtc > TimeSpan.FromMinutes(15)) throw new InvalidOperationException("Backup expired. Create a fresh attendance backup.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (Hash(await SnapshotAsync()) != backup.Fingerprint) throw new InvalidOperationException("Attendance or employee records changed. Create a fresh backup and review the counts again.");
        await db.CorrectionRequests.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.OvertimeApprovals.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.AttendanceDays.IgnoreQueryFilters().ExecuteDeleteAsync();
        await db.ZkPunchReviews.ExecuteDeleteAsync(); await db.ZkPunchs.ExecuteDeleteAsync();
        await db.ZkDeviceCommands.ExecuteDeleteAsync();
        db.AuditLogs.Add(new() { Actor = actor, Action = $"Attendance-only reset; private backup {id:N}. Employee profiles, accounts, salaries, payroll, leave, device pairing and audit history retained. Terminal templates unchanged." });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public async Task RemoveEmployeeBiometricsAsync(Guid backupId, int deviceId, string actor)
    {
        var backup = await ReadAsync(backupId, actor) ?? throw new InvalidOperationException("Create a fresh backup first.");
        if (DateTime.UtcNow - backup.CreatedUtc > TimeSpan.FromMinutes(15)) throw new InvalidOperationException("Create a fresh backup first.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var employees = await db.Employees.IgnoreQueryFilters().OrderBy(e => e.Id).ToListAsync();
        var savedIds = backup.Tables["Employees retained"].EnumerateArray().Select(e => e.GetProperty("Id").GetInt32()).Order().ToArray();
        if (!savedIds.SequenceEqual(employees.Select(e => e.Id)) || employees.Count is < 1 or > 20 || employees.Any(e => !ZkEmployeeCommands.ValidPin(e.ZkPin)))
            throw new InvalidOperationException("Employee selection changed or contains invalid PINs. Review a fresh backup. At most 20 employee profiles can be reset together.");
        var device = await db.ZkDevices.SingleOrDefaultAsync(d => d.Id == deviceId && d.PushSerial != null && d.PushAddress != null);
        var now = DateTime.UtcNow;
        if (device == null || device.LastPushSeenUtc == null || device.LastPushSeenUtc < now.AddMinutes(-5)) throw new InvalidOperationException("Select an online paired terminal.");
        if (await db.ZkDeviceCommands.AnyAsync(c => c.DeviceId == deviceId && c.Serial == device.PushSerial && c.Address == device.PushAddress && c.Result == null && c.ExpiresUtc > now))
            throw new InvalidOperationException("The terminal has a pending command. Wait for it to finish or expire before retrying.");
        foreach (var employee in employees)
        foreach (var type in new[] { 1, 2 })
        {
            var command = new ZkDeviceCommand { DeviceId = device.Id, Serial = device.PushSerial!, Address = device.PushAddress!, Pin = employee.ZkPin!,
                DeleteTemplate = true, BiometricType = type, ExpiresUtc = now.AddMinutes(10) };
            db.ZkDeviceCommands.Add(command);
        }
        db.AuditLogs.Add(new() { Actor = actor, Action = $"Admin requested per-employee fingerprint/face removal on device {deviceId}, PINs {string.Join(",", employees.Select(e=>e.ZkPin))}; backup {backupId:N}. Employee profiles and attendance retained." });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
