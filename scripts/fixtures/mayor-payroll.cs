using System.Security.Claims;
using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
var cs=Environment.GetEnvironmentVariable("RELEASE_FIXTURE_CONNECTION")!;
if(!cs.Contains("127.0.0.1")||!cs.Contains("native_admin_fixture"))throw new Exception("Disposable fixture required");
var options=new DbContextOptionsBuilder<HrDbContext>().UseMySql(cs,new MySqlServerVersion(new Version(8,0,0))).Options;
var actors=new Dictionary<string,string>();
using(var db=new HrDbContext(options)){
 foreach(var role in new[]{"HR","Finance","General Secretary","Mayor","Deputy Mayor"}){
  var user=new ApplicationUser{Id=Guid.NewGuid().ToString(),UserName="fixture-"+role,IsEnabled=true};db.Users.Add(user);actors[role]=user.Id;
  var rid=await db.Roles.Where(r=>r.Name==role).Select(r=>r.Id).SingleAsync();db.UserRoles.Add(new(){UserId=user.Id,RoleId=rid});
 }await db.SaveChangesAsync();
}
HrDbContext Context(string role){var principal=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,actors[role]),new Claim(ClaimTypes.Role,role)},"test"));return new(options,new HttpContextAccessor{HttpContext=new DefaultHttpContext{User=principal}});}
PayrollService Service(HrDbContext db){var calendar=new CalendarService(db);return new(db,calendar,new AttendanceService(db,calendar));}
int id;
using(var db=Context("HR")){var run=new PayrollPeriod{From=new(2026,12,1),To=new(2026,12,31),WorkingDays=26,Status="Calculated"};db.PayrollPeriods.Add(run);await db.SaveChangesAsync();run.SourceHash=await Service(db).HashAsync(run);await db.SaveChangesAsync();id=run.Id;}
async Task Decide(string role,string action,string expected,bool deny=false){using var db=Context(role);try{await Service(db).DecideAsync(id,action,actors[role],"Fixture reason",dbActor(db,role));if(deny)throw new Exception("Unauthorized transition accepted");}catch(InvalidOperationException)when(deny){}var status=await db.PayrollPeriods.AsNoTracking().Where(p=>p.Id==id).Select(p=>p.Status).SingleAsync();if(status!=expected)throw new Exception(role+" "+action+" expected "+expected+", got "+status);}
ClaimsPrincipal dbActor(HrDbContext db,string role)=>new(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,actors[role]),new Claim(ClaimTypes.Role,role)},"test"));
await Decide("Finance","Submit","Submitted");
await Decide("Mayor","Approve","Submitted",true);
await Decide("General Secretary","Approve","SecretaryApproved");
await Decide("Finance","Paid","SecretaryApproved",true);
await Decide("Deputy Mayor","Approve","SecretaryApproved",true);
using(var db=Context("Deputy Mayor")){try{await PayrollDelegation.SetAsync(db,actors["Deputy Mayor"],true);throw new Exception("Deputy granted own access");}catch(InvalidOperationException){}}
using(var db=Context("Mayor"))await PayrollDelegation.SetAsync(db,actors["Deputy Mayor"],true);
using(var db=Context("Deputy Mayor"))if(!await PayrollDelegation.CanApproveAsync(db))throw new Exception("Deputy grant ignored");
using(var db=Context("Mayor"))await PayrollDelegation.SetAsync(db,actors["Deputy Mayor"],false);
await Decide("Deputy Mayor","Approve","SecretaryApproved",true);
using(var db=Context("Mayor"))await PayrollDelegation.SetAsync(db,actors["Deputy Mayor"],true);
await Decide("Deputy Mayor","Approve","Locked");
await Decide("Finance","Paid","Paid");
using(var db=Context("Mayor")){var run=await db.PayrollPeriods.SingleAsync(p=>p.Id==id);run.Status="SecretaryApproved";await db.SaveChangesAsync();}
await Decide("Mayor","Reject","Submitted");await Decide("General Secretary","Reject","Calculated");await Decide("Finance","Reject","Draft");
using(var db=Context("Mayor")){await db.UserRoles.Where(r=>r.UserId==actors["Mayor"]).ExecuteDeleteAsync();}
using(var db=Context("Deputy Mayor"))if(await PayrollDelegation.CanApproveAsync(db))throw new Exception("Inactive Mayor role retained delegate power");
if(EmployeeContact.Phone("615000001")!="+252615000001"||EmployeeContact.Phone("+252")!=null||EmployeeContact.Email(" ")!=null)throw new Exception("Contact validation failed");
Console.WriteLine("PASS ordered Finance → Secretary → delegated Mayor approval, premature payment denial, revocation, rejection routing and contact normalization.");

foreach(var (status,office) in new[]{("Draft","HR"),("Calculated","Admin / Finance"),("Reviewed","Admin / Finance"),("Submitted","General Secretary"),("SecretaryApproved","Mayor / authorized Deputy Mayor"),("Locked","Admin / Finance — payment"),("Paid","Completed")})if(PayrollWorkflow.Office(status)!=office)throw new Exception("Incorrect office: "+status);
if(EmployeeTracking.LeaveOffice("Pending")!="HR"||EmployeeTracking.LeaveOffice(LeaveService.Submitted)!="General Secretary"||EmployeeTracking.LeaveOffice("Approved")!="Completed")throw new Exception("Incorrect leave office");
