using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class PersonalHistory
{
    public static void Map(WebApplication app)=>app.MapGet("/api/mobile/v2/history/{section}",Read).RequireAuthorization(NativeMobileApi.Policy);
    static async Task<IResult> Page<T>(IQueryable<T> query,int page,int size){
        var total=await query.CountAsync();var pages=Math.Max(1,(total+size-1)/size);page=Math.Clamp(page,1,pages);
        return Results.Ok(new{Items=await query.Skip((page-1)*size).Take(size).ToListAsync(),Total=total,Page=page,PageSize=size,TotalPages=pages});
    }
    static async Task<IResult> Read(string section,string? search,string? status,DateTime? from,DateTime? to,int? page,int? pageSize,HrDbContext db,ModuleAccess access,HttpContext ctx){
        ctx.Response.Headers.CacheControl="no-store";
        if(section is not ("attendance" or "payroll" or "tasks" or "meetings"))return Results.NotFound();
        var key=section switch{"attendance"=>"personal.workspace","payroll"=>"personal.payslips","tasks"=>"tasks.mine",_=>"meetings.mine"};
        if(!MenuPermissions.Allows(await access.BlockedAsync(),key))return Results.StatusCode(403);
        if(search?.Length>120||status?.Length>60||from?.Year is <1900 or >9998||to?.Year is <1900 or >9998||from>to)return Results.BadRequest(new{message="Enter a valid date range and search up to 120 characters."});
        search=search?.Trim();status=status?.Trim();var size=pageSize is 20 or 50 or 100 or 200?pageSize.Value:20;var number=page??1;
        var employee=await db.Users.Where(u=>u.Id==db.ActorId).Select(u=>u.EmployeeId).SingleOrDefaultAsync();
        if(section=="attendance"){
            var q=db.AttendanceDays.AsNoTracking().Where(d=>employee.HasValue&&d.EmployeeId==employee);
            if(from.HasValue)q=q.Where(d=>d.Date>=from.Value.Date);if(to.HasValue)q=q.Where(d=>d.Date<to.Value.Date.AddDays(1));
            if(!string.IsNullOrEmpty(status))q=q.Where(d=>d.Status==status);
            if(!string.IsNullOrEmpty(search))q=q.Where(d=>d.Status.Contains(search)||(d.StatusMessage!=null&&d.StatusMessage.Contains(search)));
            return await Page(q.OrderByDescending(d=>d.Date).ThenByDescending(d=>d.Id).Select(d=>new{d.Id,d.Date,d.Status,d.FirstIn,d.LastOut,d.WorkedHours,d.MissingMinutes,d.LateMinutes,d.StatusMessage}),number,size);
        }
        if(section=="payroll"){
            var q=from l in db.PayrollLines.AsNoTracking() join p in db.PayrollPeriods on l.PayrollPeriodId equals p.Id where employee.HasValue&&l.EmployeeId==employee&&db.Payslips.Any(s=>s.PayrollLineId==l.Id&&s.IsPublished) select new{l.Id,p.From,p.To,p.Status,l.Currency,l.Net,l.Gross,l.AttendanceApplied,l.UnpaidLeave};
            if(from.HasValue)q=q.Where(p=>p.To>=from.Value.Date);if(to.HasValue)q=q.Where(p=>p.From<to.Value.Date.AddDays(1));
            if(!string.IsNullOrEmpty(status))q=q.Where(p=>p.Status==status);if(!string.IsNullOrEmpty(search))q=q.Where(p=>p.Currency.Contains(search)||p.Status.Contains(search));
            return await Page(q.OrderByDescending(p=>p.From).ThenByDescending(p=>p.Id),number,size);
        }
        if(section=="tasks"){
            var q=OperationsPolicy.Tasks(db,db.ActorId!).AsNoTracking();
            if(from.HasValue)q=q.Where(t=>t.DueDate>=from.Value.Date);if(to.HasValue)q=q.Where(t=>t.DueDate<to.Value.Date.AddDays(1));
            if(!string.IsNullOrEmpty(status)){if(!Enum.TryParse<TaskProgress>(status,true,out var progress)||!Enum.IsDefined(progress))return Results.BadRequest(new{message="Select a task status."});q=q.Where(t=>t.Status==progress);}
            if(!string.IsNullOrEmpty(search))q=q.Where(t=>t.Title.Contains(search)||t.Description.Contains(search)||(t.Responsibility!=null&&t.Responsibility.Contains(search)));
            return await Page(q.OrderBy(t=>t.Status>=TaskProgress.Done).ThenBy(t=>t.DueDate==null).ThenBy(t=>t.DueDate).ThenByDescending(t=>t.Id).Select(t=>new{t.Id,t.Title,t.Responsibility,t.Description,Status=t.Status.ToString(),t.DueDate,t.AssigneeId,t.TeamId,CanManage=db.IsAdmin||t.OwnerId==db.ActorId,AssigneeName=db.Users.Where(u=>u.Id==t.AssigneeId).Select(u=>db.Employees.Where(e=>e.Id==u.EmployeeId).Select(e=>e.FullName).FirstOrDefault()??u.UserName).FirstOrDefault()}),number,size);
        }
        var meetings=OperationsPolicy.Meetings(db,db.ActorId!).AsNoTracking();var now=DateTime.UtcNow;
        if(from.HasValue){var start=OperationsPolicy.ToUtc(from.Value.Date);meetings=meetings.Where(m=>m.StartsUtc>=start);}if(to.HasValue){var end=OperationsPolicy.ToUtc(to.Value.Date.AddDays(1));meetings=meetings.Where(m=>m.StartsUtc<end);}
        meetings=status switch{"Upcoming"=>meetings.Where(m=>!m.Cancelled&&m.EndedUtc==null&&m.StartsUtc>now),"In progress"=>meetings.Where(m=>!m.Cancelled&&m.EndedUtc==null&&m.StartsUtc<=now&&m.EndsUtc>now),"Ended"=>meetings.Where(m=>!m.Cancelled&&(m.EndedUtc!=null||m.EndsUtc<=now)),"Cancelled"=>meetings.Where(m=>m.Cancelled),_=>meetings};
        if(!string.IsNullOrEmpty(search))meetings=meetings.Where(m=>m.Title.Contains(search)||m.Agenda.Contains(search)||(m.Location!=null&&m.Location.Contains(search)));
        return await Page(meetings.OrderBy(m=>m.Cancelled||m.EndedUtc!=null||m.EndsUtc<=now).ThenByDescending(m=>m.StartsUtc).ThenByDescending(m=>m.Id).Select(m=>new{m.Id,m.Title,m.Agenda,StartsUtc=DateTime.SpecifyKind(m.StartsUtc,DateTimeKind.Utc),EndsUtc=DateTime.SpecifyKind(m.EndsUtc,DateTimeKind.Utc),EndedUtc=m.EndedUtc.HasValue?(DateTime?)DateTime.SpecifyKind(m.EndedUtc.Value,DateTimeKind.Utc):null,m.Cancelled,m.Location,m.JoinUrl,Attending=m.Participants.Count(p=>p.AttendedUtc!=null),Invited=m.Participants.Count(),IsOwner=m.OwnerId==db.ActorId}),number,size);
    }
}
