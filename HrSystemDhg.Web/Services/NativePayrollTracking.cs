using HrSystemDhg.Web.Data;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class NativePayrollTracking
{
    public sealed record Grant(bool Active);
    public sealed record Decision(string Action,string? Reason);
    public static void Map(WebApplication app){
        var api=app.MapGroup("/api/mobile/v2").RequireAuthorization(NativeMobileApi.Policy);
        api.MapGet("/workflow",async(HrDbContext db,ModuleAccess access)=>!ModuleAccess.Allows(await access.BlockedAsync(),"personal")?Results.StatusCode(403):Results.Ok(await EmployeeTracking.ReadAsync(db)));
        api.MapGet("/payroll-review",async(HttpContext ctx,HrDbContext db,ModuleAccess access)=>{
            if(!await Allowed(ctx,access))return Results.StatusCode(403);
            var delegated=await PayrollDelegation.CanApproveAsync(db);
            var runs=await db.PayrollPeriods.AsNoTracking().OrderByDescending(p=>p.From).Take(50).ToListAsync();
            return Results.Ok(runs.Select(p=>new{p.Id,p.From,p.To,p.Status,Stage=PayrollWorkflow.Label(p.Status),Actions=new[]{"Submit","Approve","Reject"}.Where(a=>PayrollWorkflow.CanDecide(ctx.User,p.Status,a,delegated)).ToArray()}));
        });
        api.MapGet("/payroll-review/{id:int}",async(int id,HttpContext ctx,HrDbContext db,ModuleAccess access)=>{
            if(!await Allowed(ctx,access))return Results.StatusCode(403);
            var run=await db.PayrollPeriods.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id);if(run==null)return Results.NotFound();
            var delegated=await PayrollDelegation.CanApproveAsync(db);
            var lines=await (from line in db.PayrollLines.AsNoTracking() join employee in db.Employees on line.EmployeeId equals employee.Id where line.PayrollPeriodId==id orderby employee.FullName select new{line.Id,employee.FullName,employee.EmployeeNumber,line.Currency,line.Gross,line.AttendanceApplied,line.UnpaidLeave,line.Net}).Take(2000).ToListAsync();
            return Results.Ok(new{run.Id,run.From,run.To,run.Status,Stage=PayrollWorkflow.Label(run.Status),Lines=lines,Actions=new[]{"Submit","Approve","Reject"}.Where(a=>PayrollWorkflow.CanDecide(ctx.User,run.Status,a,delegated)).ToArray()});
        });
        api.MapGet("/payroll-delegates",async(HttpContext ctx,HrDbContext db,ModuleAccess access)=>{
            if(!await Allowed(ctx,access)||!await PayrollDelegation.HasRoleAsync(db,db.ActorId,"Mayor"))return Results.StatusCode(403);
            var users=await (from u in db.Users join m in db.UserRoles on u.Id equals m.UserId join r in db.Roles on m.RoleId equals r.Id where u.IsEnabled&&r.Name=="Deputy Mayor" select new{u.Id,Name=u.UserName??u.Email??u.Id}).ToListAsync();
            var grants=await PayrollDelegation.EffectiveDeputies(db).ToListAsync();
            return Results.Ok(users.Select(u=>new{u.Id,u.Name,Active=grants.Contains(u.Id)}));
        });
        api.MapPost("/payroll-delegates/{id}",async(string id,Grant input,HttpContext ctx,HrDbContext db,ModuleAccess access)=>{
            if(!await Allowed(ctx,access)||!await PayrollDelegation.HasRoleAsync(db,db.ActorId,"Mayor"))return Results.StatusCode(403);
            try{await PayrollDelegation.SetAsync(db,id,input.Active);return Results.Ok(new{message="Deputy approval access updated."});}catch(InvalidOperationException error){return Results.BadRequest(new{message=error.Message});}
        });
        api.MapPost("/payroll-review/{id:int}",async(int id,Decision input,HttpContext ctx,HrDbContext db,ModuleAccess access,PayrollService payroll)=>{
            if(!await Allowed(ctx,access))return Results.StatusCode(403);
            if(input.Action is not ("Submit" or "Approve" or "Reject"))return Results.BadRequest(new{message="Choose an approval action."});
            if(!await db.PayrollPeriods.AnyAsync(p=>p.Id==id))return Results.NotFound();
            try{await payroll.DecideAsync(id,input.Action,db.ActorId!,input.Reason,ctx.User);return Results.Ok(new{message="Payroll stage updated."});}catch(InvalidOperationException error){return Results.BadRequest(new{message=error.Message});}
        });
    }
    static async Task<bool> Allowed(HttpContext ctx,ModuleAccess access)=>new[]{"Admin","HR","Finance","General Secretary","Mayor","Deputy Mayor"}.Any(ctx.User.IsInRole)&&MenuPermissions.Allows(await access.BlockedAsync(),"payroll.manage");
}
