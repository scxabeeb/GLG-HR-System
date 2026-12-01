using HrSystemDhg.Web.Data;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Services;
public static class TaskComments
{
    public static async Task AddAsync(HrDbContext db,ModuleAccess access,int id,string? text){
        var denied=await access.BlockedAsync();
        if(!MenuPermissions.Allows(denied,"tasks.mine")&&!MenuPermissions.Allows(denied,"tasks.manage"))throw new UnauthorizedAccessException();
        text=text?.Trim();if(string.IsNullOrEmpty(text)||text.Length>2000||text.Any(c=>char.IsControl(c)&&c!='\n'&&c!='\r'&&c!='\t'))throw new ArgumentException("Enter a comment of 1–2,000 characters.");
        var task=await db.WorkTasks.SingleOrDefaultAsync(t=>t.Id==id&&(db.IsAdmin||t.AssigneeId==db.ActorId||t.OwnerId==db.ActorId));
        if(task==null)throw new UnauthorizedAccessException();
        task.UpdatedUtc=DateTime.UtcNow;
        var other=task.OwnerId==db.ActorId?task.AssigneeId:task.OwnerId;
        if(other!=db.ActorId&&await db.Users.AnyAsync(u=>u.Id==other&&u.IsEnabled))db.OperationsNotifications.Add(new(){RecipientId=other,TaskId=id,Kind=HrSystemDhg.Web.Models.OperationsNoticeKind.TaskProgress,Title=("New comment: "+task.Title)[..Math.Min(160,13+task.Title.Length)],CreatedUtc=DateTime.UtcNow});
        db.TaskActivities.Add(new(){TaskId=id,ActorId=db.ActorId!,Action="Comment added",Note=text,RecordedUtc=DateTime.UtcNow});
        db.AuditLogs.Add(new(){Actor=db.ActorId!,Action=$"Added comment to task {id}"});await db.SaveChangesAsync();
    }
}
