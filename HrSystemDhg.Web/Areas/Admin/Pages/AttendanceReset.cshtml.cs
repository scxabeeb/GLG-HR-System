using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace HrSystemDhg.Web.Pages.Admin;
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AttendanceResetModel(HrDbContext db, IWebHostEnvironment env) : PageModel
{
    AttendanceHistoryReset Reset => new(db, env);
    string Actor => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
    public Dictionary<string, JsonElement> Tables = [];
    public List<HrSystemDhg.Web.Models.ZkDevice> Devices = [];
    [BindProperty(SupportsGet = true)] public Guid? BackupId { get; set; }
    [BindProperty] public string? Confirmation { get; set; }
    public async Task OnGetAsync() { Tables = await Reset.SnapshotAsync(); Devices = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(db.ZkDevices.Where(d=>d.PushSerial!=null && d.PushAddress!=null)); }
    public async Task<IActionResult> OnPostTerminalBiometricsAsync(int deviceId)
    {
        if(Confirmation!="REMOVE TERMINAL BIOMETRICS" || BackupId==null) ModelState.AddModelError("", "Create a backup and type REMOVE TERMINAL BIOMETRICS exactly.");
        if(!ModelState.IsValid){await OnGetAsync();return Page();}
        try {await Reset.RemoveEmployeeBiometricsAsync(BackupId!.Value,deviceId,Actor);}
        catch(InvalidOperationException error){ModelState.AddModelError("",error.Message);await OnGetAsync();return Page();}
        TempData["Result"]="Fingerprint and face removal commands queued for the backed-up employee PINs only. Verify the terminal responses before clearing ERP history.";
        return RedirectToPage(new{BackupId});
    }
    public async Task<IActionResult> OnPostBackupAsync() => RedirectToPage(new { BackupId = (await Reset.CreateAsync(Actor)).Id });
    public async Task<IActionResult> OnGetDownloadAsync(Guid id)
    {
        var backup = await Reset.ReadAsync(id, Actor);
        return backup == null ? NotFound() : File(JsonSerializer.SerializeToUtf8Bytes(backup), "application/json", "attendance-history-backup.json");
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (Confirmation != "CLEAR ATTENDANCE HISTORY" || BackupId == null) ModelState.AddModelError("", "Create a backup and type CLEAR ATTENDANCE HISTORY exactly.");
        if (!ModelState.IsValid) { await OnGetAsync(); return Page(); }
        try { await Reset.ResetAsync(BackupId!.Value, Actor); }
        catch (InvalidOperationException error) { ModelState.AddModelError("", error.Message); await OnGetAsync(); return Page(); }
        TempData["Result"] = "Attendance and enrollment-command history cleared. Employee records and terminal biometrics were retained.";
        return RedirectToPage();
    }
}
