using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;
var cs=Environment.GetEnvironmentVariable("RELEASE_FIXTURE_CONNECTION")??"";
if(!cs.Contains("127.0.0.1")||!cs.Contains("native_admin_fixture"))throw new Exception("Disposable DB only");
using var db=new HrDbContext(new DbContextOptionsBuilder<HrDbContext>().UseMySql(cs,new MySqlServerVersion(new Version(8,0,0))).Options);
var user=await db.Users.SingleAsync(u=>u.UserName=="EMP0001");var admin=await db.Users.SingleAsync(u=>u.Email=="admin@example.test");
for(var i=0;i<601;i++){
 var date=new DateTime(2024,1,1).AddDays(i);
 db.AttendanceDays.Add(new(){EmployeeId=user.EmployeeId!.Value,Date=date,Status=i%2==0?"Present":"Absent",WorkedHours=i%2==0?8:0});
 db.WorkTasks.Add(new(){Title="History task "+i,Description="Own task",OwnerId=admin.Id,AssigneeId=user.Id,DueDate=date,Status=TaskProgress.Open});
}
db.WorkTasks.Add(new(){Title="Private other task",OwnerId=admin.Id,AssigneeId=admin.Id,DueDate=new(2024,1,1)});
for(var i=0;i<35;i++){
 var start=new DateTime(2024,1,1,4,0,0).AddDays(i);
 db.WorkMeetings.Add(new(){Title="History meeting "+i,Agenda="Own agenda",OwnerId=admin.Id,StartsUtc=start,EndsUtc=start.AddHours(1),Participants=[new(){UserId=user.Id}]});
}
db.WorkMeetings.Add(new(){Title="Private other meeting",OwnerId=admin.Id,StartsUtc=new(2024,1,1),EndsUtc=new(2024,1,2)});
for(var i=0;i<26;i++){
 var from=new DateTime(2024,1,1).AddMonths(i);var period=new PayrollPeriod{From=from,To=from.AddMonths(1).AddDays(-1),Status="Paid",WorkingDays=26};db.PayrollPeriods.Add(period);await db.SaveChangesAsync();
 var line=new PayrollLine{EmployeeId=user.EmployeeId!.Value,PayrollPeriodId=period.Id,Gross=400,Net=400};db.PayrollLines.Add(line);await db.SaveChangesAsync();db.Payslips.Add(new(){PayrollLineId=line.Id,IsPublished=i!=25});
}
await db.SaveChangesAsync();Console.WriteLine("Seeded personal history fixture.");
