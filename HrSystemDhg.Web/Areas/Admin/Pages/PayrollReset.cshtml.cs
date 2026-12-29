using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace HrSystemDhg.Web.Pages.Admin;
[Authorize(Roles="Admin")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class PayrollResetModel(HrDbContext db,IWebHostEnvironment env):PageModel
{
    AttendanceHistoryReset Reset=>new(db,env);
    string Actor=>User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
    public Dictionary<string,JsonElement> Tables=[];
    [BindProperty(SupportsGet=true)]public Guid? BackupId{get;set;}
    [BindProperty]public string? Confirmation{get;set;}
    public async Task OnGetAsync()=>Tables=await Reset.PayrollSnapshotAsync();
    public async Task<IActionResult> OnPostBackupAsync()=>RedirectToPage(new{BackupId=(await Reset.CreatePayrollBackupAsync(Actor)).Id});
    public async Task<IActionResult> OnGetDownloadAsync(Guid id)
    {
        var backup=await Reset.ReadAsync(id,Actor);
        return backup==null||!backup.Tables.ContainsKey("Payroll runs")?NotFound():File(JsonSerializer.SerializeToUtf8Bytes(backup),"application/json","payroll-history-backup.json");
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if(Confirmation!="CLEAR GENERATED PAYROLL"||BackupId==null)ModelState.AddModelError("","Create a payroll backup and type CLEAR GENERATED PAYROLL exactly.");
        if(!ModelState.IsValid){await OnGetAsync();return Page();}
        try{await Reset.ResetPayrollAsync(BackupId!.Value,Actor);}
        catch(InvalidOperationException error){ModelState.AddModelError("",error.Message);await OnGetAsync();return Page();}
        TempData["Result"]="Generated payroll runs, lines, deductions and payslips cleared. Employee profiles and registered salaries retained.";
        return RedirectToPage();
    }
}
