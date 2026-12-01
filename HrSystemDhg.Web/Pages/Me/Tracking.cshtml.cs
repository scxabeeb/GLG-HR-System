using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace HrSystemDhg.Web.Pages.Me;
public class TrackingModel(HrDbContext db,ModuleAccess access):PageModel
{
    public EmployeeTracking.Summary Items {get;private set;}=new([],[],false);
    public async Task<IActionResult> OnGetAsync(){if(!ModuleAccess.Allows(await access.BlockedAsync(),"personal"))return Forbid();Response.Headers.CacheControl="no-store";Items=await EmployeeTracking.ReadAsync(db);return Page();}
}
