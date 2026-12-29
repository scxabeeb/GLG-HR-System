using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

public static class AttendanceResetChecks
{
    public static async Task RunAsync(HrDbContext db, Action<bool,string> check)
    {
        if (await db.Employees.AnyAsync()) throw new Exception("Reset fixture requires an empty disposable integration database.");
        var root = Path.Combine(Path.GetTempPath(), "attendance-reset-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var employees = Enumerable.Range(1,3).Select(i=>new Employee { FullName="Fixture "+i, EmployeeNumber="EMP000"+i, ZkPin=i.ToString(), Phone="+25261000000"+i }).ToArray();
            db.Employees.AddRange(employees);
            var device = new ZkDevice { Name="Fixture", Endpoint="Fixture", PushSerial="FIXTURE", PushAddress="192.168.1.20" };
            db.ZkDevices.Add(device); await db.SaveChangesAsync();
            db.SalaryVersions.Add(new() {EmployeeId=employees[0].Id, Basic=400, EffectiveFrom=new DateTime(2026,1,1)});
            db.AttendanceDays.Add(new() {EmployeeId=employees[0].Id,Date=new DateTime(2026,12,29)});
            db.ZkPunchs.Add(new() {DeviceId=device.Id,Pin="1",PunchTime=new DateTime(2026,12,29,6,30,0)});
            db.ZkDeviceCommands.Add(new() {DeviceId=device.Id,Serial="FIXTURE",Address="192.168.1.20",Pin="1",FingerSlot=0,ExpiresUtc=DateTime.UtcNow.AddMinutes(3)});
            await db.SaveChangesAsync();
            var reset = new AttendanceHistoryReset(db,new EnvironmentStub{ContentRootPath=root});
            var backup = await reset.CreateAsync("fixture-admin");
            check(await reset.ReadAsync(backup.Id,"another-admin")==null,"attendance backup is restricted to its creator");
            check(backup.Tables["Employees retained"].GetArrayLength()==3,"attendance reset preview retains three employee records");
            db.ZkPunchs.Add(new() {DeviceId=device.Id,Pin="2",PunchTime=new DateTime(2026,12,29,6,31,0)});await db.SaveChangesAsync();
            try { await reset.ResetAsync(backup.Id,"fixture-admin"); throw new Exception("Stale backup was accepted"); }
            catch(InvalidOperationException){check(await db.ZkPunchs.CountAsync()==2,"stale attendance backup cannot delete changed records");}
            backup=await reset.CreateAsync("fixture-admin");
            device.LastPushSeenUtc=DateTime.UtcNow;
            await db.ZkDeviceCommands.ExecuteUpdateAsync(s=>s.SetProperty(c=>c.ExpiresUtc,DateTime.UtcNow.AddMinutes(-1)));
            await db.SaveChangesAsync();
            backup=await reset.CreateAsync("fixture-admin");
            await reset.RemoveEmployeeBiometricsAsync(backup.Id,device.Id,"fixture-admin");
            check(await db.ZkDeviceCommands.CountAsync(c=>c.DeleteTemplate)==6 && await db.Employees.CountAsync()==3,"biometric reset queues six PIN-scoped removal commands and retains profiles");
            backup=await reset.CreateAsync("fixture-admin");
            await reset.ResetAsync(backup.Id,"fixture-admin");db.ChangeTracker.Clear();
            check(await db.Employees.CountAsync()==3 && await db.SalaryVersions.CountAsync()==1 && await db.ZkDevices.CountAsync()==1,"attendance reset preserves employees, salaries and device pairing");
            check(!await db.AttendanceDays.AnyAsync() && !await db.ZkPunchs.AnyAsync() && !await db.ZkDeviceCommands.AnyAsync(),"attendance-only reset clears punches, daily records and enrollment commands");
            check(await db.AuditLogs.AnyAsync(x=>x.Action.Contains("Attendance-only reset")),"attendance reset retains an audit trail and private backup");
            var period=new PayrollPeriod{From=new DateTime(2026,12,1),To=new DateTime(2026,12,31),Status="Paid"};
            db.PayrollPeriods.Add(period);await db.SaveChangesAsync();
            var line=new PayrollLine{PayrollPeriodId=period.Id,EmployeeId=employees[0].Id,Basic=400,Gross=400,Net=390};
            db.PayrollLines.Add(line);await db.SaveChangesAsync();
            db.Payslips.Add(new(){PayrollLineId=line.Id,IsPublished=true});
            db.PayrollDeductions.Add(new(){PayrollLineId=line.Id,Date=new DateTime(2026,12,1),Type="Attendance",Calculated=10,Applied=10});await db.SaveChangesAsync();
            try{await reset.ResetPayrollAsync(backup.Id,"fixture-admin");throw new Exception("Attendance backup accepted for payroll deletion");}
            catch(InvalidOperationException){check(await db.PayrollPeriods.CountAsync()==1,"payroll reset requires a payroll-specific backup");}
            var payrollBackup=await reset.CreatePayrollBackupAsync("fixture-admin");
            check(payrollBackup.Tables["Payroll runs"].GetArrayLength()==1 && payrollBackup.Tables["Payslips"].GetArrayLength()==1,"payroll backup captures runs and published payslips");
            await reset.ResetPayrollAsync(payrollBackup.Id,"fixture-admin");db.ChangeTracker.Clear();
            check(!await db.PayrollPeriods.AnyAsync()&&!await db.PayrollLines.AnyAsync()&&!await db.Payslips.AnyAsync()&&!await db.PayrollDeductions.AnyAsync(),"generated payroll reset removes dependent records in correct order");
            check(await db.Employees.CountAsync()==3 && (await db.SalaryVersions.SingleAsync()).Basic==400,"payroll reset preserves the three employees and registered basic salary");
        }
        finally { Directory.Delete(root,true); }
    }
    sealed class EnvironmentStub : IWebHostEnvironment
    {
        public string ApplicationName {get;set;}="Fixture";
        public string EnvironmentName {get;set;}="Development";
        public string WebRootPath {get;set;}="";
        public IFileProvider WebRootFileProvider {get;set;}=new NullFileProvider();
        public string ContentRootPath {get;set;}="";
        public IFileProvider ContentRootFileProvider {get;set;}=new NullFileProvider();
    }
}
