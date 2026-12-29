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
        var tables = await SnapshotAsync();
        var backup = new Backup(Guid.NewGuid(), actor, DateTime.UtcNow, Hash(tables), tables);
        Directory.CreateDirectory(Root);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        await File.WriteAllBytesAsync(PathFor(backup.Id), JsonSerializer.SerializeToUtf8Bytes(backup));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(PathFor(backup.Id), UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return backup;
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
}
