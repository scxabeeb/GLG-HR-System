using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
var cs=Environment.GetEnvironmentVariable("RELEASE_FIXTURE_CONNECTION")??"";if(!cs.Contains("127.0.0.1")||!cs.Contains("native_admin_fixture"))throw new Exception("Disposable DB only");
using var db=new HrDbContext(new DbContextOptionsBuilder<HrDbContext>().UseMySql(cs,new MySqlServerVersion(new Version(8,0,0))).Options);
foreach(var name in new[]{"management","procurement","finance","secretary","mayor","stores","hr"}){
 var u=new ApplicationUser{UserName="proc-"+name,NormalizedUserName=("proc-"+name).ToUpperInvariant(),IsEnabled=true,MustChangePassword=false,SecurityStamp=Guid.NewGuid().ToString()};u.PasswordHash=new PasswordHasher<ApplicationUser>().HashPassword(u,"proc-fixture-123");db.Users.Add(u);
 var role=name switch{"management"=>"Management","procurement"=>"Procurement","finance"=>"Finance","secretary"=>"General Secretary","mayor"=>"Mayor","hr"=>"HR",_=>"Stores"};var rid=await db.Roles.Where(r=>r.Name==role).Select(r=>r.Id).SingleAsync();db.UserRoles.Add(new(){UserId=u.Id,RoleId=rid});if(name=="stores")db.UserRoles.Add(new(){UserId=u.Id,RoleId=await db.Roles.Where(r=>r.Name=="Logistics").Select(r=>r.Id).SingleAsync()});
}await db.SaveChangesAsync();Console.WriteLine("Procurement fixture officers ready.");
