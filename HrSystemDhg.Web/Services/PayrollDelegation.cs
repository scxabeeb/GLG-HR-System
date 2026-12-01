using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class PayrollDelegation
{
    public static Task<bool> HasRoleAsync(HrDbContext db,string? actor,string role)=>
        (from user in db.Users join membership in db.UserRoles on user.Id equals membership.UserId join r in db.Roles on membership.RoleId equals r.Id where user.Id==actor&&user.IsEnabled&&r.Name==role select user.Id).AnyAsync();
    public static IQueryable<string> EffectiveDeputies(HrDbContext db)=>
        from grant in db.PayrollApprovalDelegations join mayor in db.Users on grant.MayorId equals mayor.Id
        join membership in db.UserRoles on mayor.Id equals membership.UserId join role in db.Roles on membership.RoleId equals role.Id
        where grant.Active&&mayor.IsEnabled&&role.Name=="Mayor" select grant.DeputyId;
    public static async Task<bool> CanApproveAsync(HrDbContext db){
        var actor=db.ActorId;
        if(!await HasRoleAsync(db,actor,"Deputy Mayor"))return false;
        var grant=await db.Set<PayrollApprovalDelegation>().AsNoTracking().SingleOrDefaultAsync(d=>d.DeputyId==actor&&d.Active);
        return grant!=null&&await HasRoleAsync(db,grant.MayorId,"Mayor");
    }
    public static async Task SetAsync(HrDbContext db,string deputy,bool active){
        if(!await HasRoleAsync(db,db.ActorId,"Mayor"))throw new InvalidOperationException("Only a current Mayor may grant or revoke deputy payroll approval.");
        if(!await HasRoleAsync(db,deputy,"Deputy Mayor"))throw new InvalidOperationException("Select an active Deputy Mayor account.");
        var grant=await db.Set<PayrollApprovalDelegation>().SingleOrDefaultAsync(d=>d.DeputyId==deputy);
        if(grant==null){grant=new(){DeputyId=deputy};db.Add(grant);}
        grant.MayorId=db.ActorId!;grant.Active=active;grant.ChangedUtc=DateTime.UtcNow;
        db.AuditLogs.Add(new(){Actor=db.ActorId!,Action=$"Mayor {(active?"granted":"revoked")} payroll approval for Deputy Mayor {deputy}"});await db.SaveChangesAsync();
    }
}
