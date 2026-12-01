using HrSystemDhg.Web.Data;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class EmployeeTracking
{
    public sealed record Item(int Id,DateTime From,DateTime To,string Status,string Stage,int Step,string? Note=null);
    public sealed record Summary(List<Item> Leave,List<Item> Payroll,bool Linked);
    public static string LeaveStage(string status)=>status switch {"Pending" or "Manager approved"=>"With HR — awaiting submission",LeaveService.Submitted=>"With General Secretary — awaiting approval","Approved"=>"Approved","Rejected"=>"Returned / rejected","Cancelled"=>"Cancelled",_=>status};
    public static async Task<Summary> ReadAsync(HrDbContext db){
        var employee=await db.Users.Where(u=>u.Id==db.ActorId&&u.IsEnabled).Select(u=>u.EmployeeId).SingleOrDefaultAsync();
        if(employee==null)return new([],[],false);
        var leave=await db.LeaveRequests.IgnoreQueryFilters().AsNoTracking().Where(l=>l.EmployeeId==employee).OrderByDescending(l=>l.Id).Take(100).ToListAsync();
        var periods=await db.PayrollPeriods.IgnoreQueryFilters().AsNoTracking().Where(p=>db.PayrollLines.IgnoreQueryFilters().Any(l=>l.PayrollPeriodId==p.Id&&l.EmployeeId==employee)||db.EmployeeAssignments.IgnoreQueryFilters().Any(a=>a.EmployeeId==employee&&(p.BranchId==null||a.BranchId==p.BranchId)&&a.EffectiveFrom<=p.To&&(a.EffectiveTo==null||a.EffectiveTo>=p.From))).OrderByDescending(p=>p.From).Take(24).ToListAsync();
        return new(leave.Select(l=>new Item(l.Id,l.From,l.To,l.Status,LeaveStage(l.Status),l.Status==LeaveService.Submitted?1:l.Status is "Approved" or "Rejected" or "Cancelled"?2:0,l.DecisionReason)).ToList(),periods.Select(p=>new Item(p.Id,p.From,p.To,p.Status,PayrollWorkflow.Label(p.Status),PayrollWorkflow.Stage(p.Status))).ToList(),true);
    }
}
