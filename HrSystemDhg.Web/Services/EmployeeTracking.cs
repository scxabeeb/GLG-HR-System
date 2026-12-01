using HrSystemDhg.Web.Data;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class EmployeeTracking
{
    public sealed record Item(int Id,DateTime From,DateTime To,string Status,string Stage,int Step,string? Note=null,string? CurrentOffice=null);
    // Linked remains an availability flag for older mobile clients, which used it to display a profile gate.
    public sealed record Summary(List<Item> Leave,List<Item> Payroll,bool Linked,bool Organization=false,bool CanRead=true);
    public static string LeaveStage(string status)=>status switch {"Pending" or "Manager approved"=>"With HR — awaiting submission",LeaveService.Submitted=>"With General Secretary — awaiting approval","Approved"=>"Approved","Rejected"=>"Returned / rejected","Cancelled"=>"Cancelled",_=>status};
    public static string LeaveOffice(string status)=>status switch {"Pending" or "Manager approved"=>"HR",LeaveService.Submitted=>"General Secretary","Approved"=>"Completed","Rejected"=>"Employee / HR — returned","Cancelled"=>"Closed",_=>"Not assigned"};
    public static async Task<Summary> ReadAsync(HrDbContext db,ModuleAccess? access=null){
        var account=await db.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==db.ActorId&&u.IsEnabled);
        if(account==null)return new([],[],false,false,false);
        var roles=await (from member in db.UserRoles join role in db.Roles on member.RoleId equals role.Id where member.UserId==account.Id select role.Name).ToListAsync();
        var caps=await (from member in db.UserRoles join role in db.Roles on member.RoleId equals role.Id join claim in db.RoleClaims on role.Id equals claim.RoleId where member.UserId==account.Id&&claim.ClaimType==RoleAccess.BaseRoleClaim select new{role.Name,claim.ClaimValue}).ToListAsync();
        roles.AddRange(caps.Where(c=>!RoleAccess.BuiltIn(c.Name)&&RoleAccess.CapabilityRoles.Contains(c.ClaimValue)).Select(c=>c.ClaimValue));
        var staff=roles.Any(r=>r is "Admin" or "HR" or "Management" or "General Secretary" or "Mayor" or "Deputy Mayor");
        var denied=await (access??new ModuleAccess(db)).BlockedAsync();
        var globalLeave=staff&&MenuPermissions.Allows(denied,"leave.requests");
        var globalPayroll=(staff||roles.Contains("Finance"))&&MenuPermissions.Allows(denied,"payroll.manage");
        var personal=ModuleAccess.Allows(denied,"personal");
        if(!personal&&!globalLeave&&!globalPayroll)return new([],[],false,false,false);
        var employee=account.EmployeeId;
        var leaveQuery=globalLeave?db.LeaveRequests.AsNoTracking():db.LeaveRequests.IgnoreQueryFilters().AsNoTracking().Where(l=>personal&&employee.HasValue&&l.EmployeeId==employee);
        var leave=await leaveQuery.OrderByDescending(l=>l.Id).Take(100).ToListAsync();
        var periodQuery=globalPayroll?db.PayrollPeriods.AsNoTracking():db.PayrollPeriods.IgnoreQueryFilters().AsNoTracking().Where(p=>personal&&employee.HasValue&&(db.PayrollLines.IgnoreQueryFilters().Any(l=>l.PayrollPeriodId==p.Id&&l.EmployeeId==employee)||db.EmployeeAssignments.IgnoreQueryFilters().Any(a=>a.EmployeeId==employee&&(p.BranchId==null||a.BranchId==p.BranchId)&&a.EffectiveFrom<=p.To&&(a.EffectiveTo==null||a.EffectiveTo>=p.From))));
        var periods=await periodQuery.OrderByDescending(p=>p.From).Take(24).ToListAsync();
        var ids=leave.Select(l=>l.EmployeeId).Distinct().ToArray();
        var names=globalLeave?await db.Employees.AsNoTracking().Where(e=>ids.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,e=>e.FullName+" · "+e.EmployeeNumber):new Dictionary<int,string>();
        var branches=globalPayroll?await db.Branchs.AsNoTracking().ToDictionaryAsync(b=>b.Id,b=>b.Name):new Dictionary<int,string>();
        return new(leave.Select(l=>new Item(l.Id,l.From,l.To,l.Status,LeaveStage(l.Status),l.Status==LeaveService.Submitted?1:l.Status is "Approved" or "Rejected" or "Cancelled"?2:0,globalLeave?names.GetValueOrDefault(l.EmployeeId,"Employee")+(string.IsNullOrEmpty(l.DecisionReason)?"":" · "+l.DecisionReason):l.DecisionReason,LeaveOffice(l.Status))).ToList(),periods.Select(p=>new Item(p.Id,p.From,p.To,p.Status,PayrollWorkflow.Label(p.Status),PayrollWorkflow.Stage(p.Status),globalPayroll?p.BranchId.HasValue?branches.GetValueOrDefault(p.BranchId.Value,"Branch"):"All branches":null,PayrollWorkflow.Office(p.Status))).ToList(),true,globalLeave||globalPayroll);
    }
}
