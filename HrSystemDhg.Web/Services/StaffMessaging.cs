using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public sealed class StaffMessaging(HrDbContext db,IConfiguration config,ModuleAccess access)
{
    public async Task<bool> CanSendAsync() {
        var actor=db.ActorId;
        if(actor==null||!await db.Users.AnyAsync(u=>u.Id==actor&&u.IsEnabled))return false;
        if(!await (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id where membership.UserId==actor&&role.Name!=null&&role.Name!="Employee" select role.Id).AnyAsync())return false;
        return MenuPermissions.Allows(await access.BlockedAsync(),"messages.send");
    }
    public IQueryable<Employee> EligibleEmployees()=>db.Employees.IgnoreQueryFilters().Where(e=>e.Status=="Active"&&db.Users.Any(u=>u.IsEnabled&&u.EmployeeId==e.Id));
    public bool WhatsAppReady=>WhatsAppSettings.From(config)?.StaffTemplate!=null;
    public async Task<(int Inbox,int WhatsApp)> SendAsync(Guid token,string audience,int? departmentId,int[] employees,string message,bool whatsapp) {
        if(!await CanSendAsync())throw new UnauthorizedAccessException();
        message=message.Trim();
        if(token==Guid.Empty||message.Length is <1 or >160||message.Any(char.IsControl))throw new ArgumentException("Enter a single-line message of 1–160 characters.");
        if(whatsapp&&(!WhatsAppReady||message.Contains("     ")))throw new ArgumentException("WhatsApp requires an approved staff-message template and no repeated long spaces.");
        var prior=await db.Set<StaffMessageBatch>().AsNoTracking().SingleOrDefaultAsync(b=>b.Id==token);
        if(prior!=null){if(prior.SenderId!=db.ActorId)throw new UnauthorizedAccessException();return(prior.RecipientCount,prior.WhatsAppCount);}
        var query=EligibleEmployees();var today=BusinessClock.Today;
        switch(audience){
            case "all":break;
            case "department":
                if(!departmentId.HasValue||!await db.Departments.IgnoreQueryFilters().AnyAsync(d=>d.Id==departmentId))throw new ArgumentException("Choose a department.");
                query=query.Where(e=>db.EmployeeAssignments.IgnoreQueryFilters().Any(a=>a.EmployeeId==e.Id&&a.DepartmentId==departmentId&&a.EffectiveFrom<=today&&(a.EffectiveTo==null||a.EffectiveTo>=today)));break;
            case "individual":case "group":
                employees=employees.Distinct().ToArray();
                if(employees.Length==0||audience=="individual"&&employees.Length!=1||employees.Length>10000)throw new ArgumentException("Select one employee for Individual, or one or more for Custom group.");
                query=query.Where(e=>employees.Contains(e.Id));
                if(await query.CountAsync()!=employees.Length)throw new ArgumentException("One or more selected employees are inactive or have no active account. Refresh the list.");break;
            default:throw new ArgumentException("Choose all employees, department, individual or custom group.");
        }
        var recipients=await (from user in db.Users join employee in query on user.EmployeeId equals (int?)employee.Id where user.IsEnabled select new{user.Id,employee.Phone}).Take(10001).ToListAsync();
        if(recipients.Count is 0 or >10000)throw new ArgumentException("Choose an audience with 1–10,000 active employee accounts.");
        var ids=recipients.Select(r=>r.Id).ToArray();
        var preferences=await db.WhatsAppPreferences.Where(p=>ids.Contains(p.UserId)).ToDictionaryAsync(p=>p.UserId,p=>p.Number);
        var now=DateTime.UtcNow;var queued=0;
        foreach(var recipient in recipients){var phone=OperationsNotices.NormalizePhone(recipient.Phone);var send=whatsapp&&phone!=null&&preferences.GetValueOrDefault(recipient.Id)==phone;if(send)queued++;
            db.OperationsNotifications.Add(new(){RecipientId=recipient.Id,Title=message,Kind=OperationsNoticeKind.StaffMessage,CreatedUtc=now,WhatsApp=send?WhatsAppDelivery.Queued:WhatsAppDelivery.InAppOnly});}
        db.Set<StaffMessageBatch>().Add(new(){Id=token,SenderId=db.ActorId!,Message=message,Audience=audience,CreatedUtc=now,RecipientCount=recipients.Count,WhatsAppCount=queued});
        db.AuditLogs.Add(new(){Actor=db.ActorId!,Action=$"Staff message batch {token}: {audience}; inbox {recipients.Count}; WhatsApp queued {queued}"});
        try{await db.SaveChangesAsync();}catch(DbUpdateException e)when(e.InnerException is MySqlConnector.MySqlException{Number:1062}) {
            db.ChangeTracker.Clear();var existing=await db.Set<StaffMessageBatch>().SingleOrDefaultAsync(b=>b.Id==token&&b.SenderId==db.ActorId);if(existing==null)throw;return(existing.RecipientCount,existing.WhatsAppCount);
        }
        return(recipients.Count,queued);
    }
}
