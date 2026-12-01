using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Operations;
[Authorize]
public class MessagesModel(HrDbContext db,StaffMessaging messages):PageModel
{
    [BindProperty] public Guid BatchId {get;set;}=Guid.NewGuid();
    [BindProperty] public string Audience {get;set;}="individual";
    [BindProperty] public int? DepartmentId {get;set;}
    [BindProperty] public List<int> EmployeeIds {get;set;}=[];
    [BindProperty] public string Message {get;set;}="";
    [BindProperty] public bool WhatsApp {get;set;}
    public bool WhatsAppReady=>messages.WhatsAppReady;
    public List<Employee> Employees {get;private set;}=[];
    public List<Department> Departments {get;private set;}=[];
    public List<StaffMessageBatch> Recent {get;private set;}=[];
    public async Task<IActionResult> OnGetAsync(){if(!await messages.CanSendAsync())return Forbid();await LoadAsync();return Page();}
    async Task LoadAsync(){Response.Headers.CacheControl="no-store";Employees=await messages.EligibleEmployees().OrderBy(e=>e.FullName).ToListAsync();Departments=await db.Departments.IgnoreQueryFilters().OrderBy(d=>d.Name).ToListAsync();Recent=await db.Set<StaffMessageBatch>().Where(b=>b.SenderId==db.ActorId||db.IsAdmin).OrderByDescending(b=>b.CreatedUtc).Take(50).ToListAsync();}
    public async Task<IActionResult> OnPostSendAsync(){
        if(!await messages.CanSendAsync())return Forbid();
        if(ModelState.IsValid)try{var result=await messages.SendAsync(BatchId,Audience,DepartmentId,EmployeeIds.ToArray(),Message,WhatsApp);TempData["StaffMessageNotice"]=$"Sent to {result.Inbox} employee inboxes. WhatsApp queued for {result.WhatsApp}; other recipients receive inbox only.";return RedirectToPage();}catch(ArgumentException e){ModelState.AddModelError("",e.Message);}catch(UnauthorizedAccessException){return Forbid();}
        await LoadAsync();return Page();
    }
}
