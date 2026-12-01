using System.Security.Claims;
using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
var cs=Environment.GetEnvironmentVariable("STAFF_FIXTURE_CONNECTION")!;
if(!cs.Contains("127.0.0.1")||!cs.Contains("native_admin_fixture"))throw new Exception("Disposable database only");
var options=new DbContextOptionsBuilder<HrDbContext>().UseMySql(cs,new MySqlServerVersion(new Version(8,0,0))).Options;
using var seed=new HrDbContext(options);
var employee=await seed.Users.SingleAsync(u=>u.EmployeeId!=null);
var http=new HttpContextAccessor{HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,employee.Id),new Claim(ClaimTypes.Role,"Employee")},"fixture"))}};
async Task<bool> Allowed(){using var db=new HrDbContext(options,http);return await new StaffMessaging(db,new ConfigurationBuilder().Build(),new ModuleAccess(db)).CanSendAsync();}
if(await Allowed())throw new Exception("Employee-only account could send");
await seed.UserRoles.Where(r=>r.UserId==employee.Id).ExecuteDeleteAsync();
if(await Allowed())throw new Exception("Roleless account could send");
var custom=new IdentityRole("Fixture custom sender");seed.Roles.Add(custom);seed.UserRoles.Add(new(){UserId=employee.Id,RoleId=custom.Id});await seed.SaveChangesAsync();
if(!await Allowed())throw new Exception("Custom role could not send");
seed.UserModuleRestrictions.Add(new(){UserId=employee.Id,Module="messages.send"});await seed.SaveChangesAsync();
if(await Allowed())throw new Exception("Explicit menu denial ignored");
await seed.UserModuleRestrictions.Where(r=>r.UserId==employee.Id&&r.Module=="messages.send").ExecuteDeleteAsync();
await seed.UserRoles.Where(r=>r.UserId==employee.Id).ExecuteDeleteAsync();
using(var db=new HrDbContext(options,http)){try{await new StaffMessaging(db,new ConfigurationBuilder().Build(),new ModuleAccess(db)).SendAsync(Guid.NewGuid(),"all",null,[],"Must not send",false);throw new Exception("Role revoke bypassed at send");}catch(UnauthorizedAccessException){}}
seed.UserRoles.Add(new(){UserId=employee.Id,RoleId=await seed.Roles.Where(r=>r.Name=="Employee").Select(r=>r.Id).SingleAsync()});await seed.SaveChangesAsync();
Console.WriteLine("PASS Employee-only/no-role denial, custom-role access, explicit menu denial and send-time revoked-role denial.");
