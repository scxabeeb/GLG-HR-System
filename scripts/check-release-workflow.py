# Runs exclusively inside the disposable native admin fixture.
assert 'native_admin_fixture' in env['ConnectionStrings__DefaultConnection']
for i in [2,3]:
 action('register','OnPostAsync',{'Name':'Optional email '+str(i),'Phone':'61500000'+str(i),'Title':'Officer','Hire':'2026-01-01','BranchId':b,'DepartmentId':dept})
assert sql('SELECT COUNT(*) FROM Employees WHERE WorkEmail IS NULL')=='2'
assert sql("SELECT COUNT(*) FROM AspNetUsers WHERE EmployeeId IS NOT NULL AND Email IS NULL")=='2'
assert sql("SELECT Phone FROM Employees WHERE FullName='Optional email 2'")=='+252615000002'
action('register','OnPostAsync',{'Name':'Missing phone','Title':'Officer','Hire':'2026-01-01','BranchId':b,'DepartmentId':dept},400)
action('register','OnPostAsync',{'Name':'Bad email','Phone':'+252615000004','Email':'bad','Title':'Officer','Hire':'2026-01-01','BranchId':b,'DepartmentId':dept},400)
adminid=sql("SELECT Id FROM AspNetUsers WHERE Email='admin@example.test'")
request('manage/tasks',{'id':0,'title':'Comment fixture','assigneeIds':[adminid],'priority':1},200)
taskid=sql("SELECT Id FROM WorkTasks WHERE Title='Comment fixture'")
request('manage/tasks/'+taskid+'/comments',{'text':'Work started. Need documents.'})
request('manage/tasks/'+taskid+'/comments',{'text':' '},400)
assert request('manage/tasks/'+taskid)['activity'][0]['note']=='Work started. Need documents.'
from xml.sax.saxutils import escape
worker=p/'release-check';worker.mkdir()
project=escape(str(root/'HrSystemDhg.Web/HrSystemDhg.Web.csproj'))
(worker/'check.csproj').write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><ProjectReference Include="{project}" /></ItemGroup></Project>')
shutil.copyfile(root/'scripts/fixtures/mayor-payroll.cs',worker/'Program.cs')
worker_env=os.environ.copy();worker_env['RELEASE_FIXTURE_CONNECTION']=env['ConnectionStrings__DefaultConnection']
subprocess.run(['dotnet','run','--project',str(worker/'check.csproj'),'-p:NuGetAudit=false'],env=worker_env,check=True)
tracking=request('workflow');assert tracking['linked'] and tracking['organization'] and tracking['payroll']
assert tracking['payroll'][0]['currentOffice']=='HR'
runid=sql('SELECT MAX(Id) FROM PayrollPeriods')
assert request('payroll-review/'+runid)['stage']=='HR preparation'
print('PASS optional unique emails, mandatory normalized +252 phones, task comment persistence and empty comment validation. No external messages or payments.')
# Employee endpoints must stay personal; approval and other-task comment endpoints are denied.
original_token=token
try:
 token=request('auth/login',{'username':'EMP0002','password':'EMP0002123'},auth=False)['accessToken']
 token=request('auth/password',{'current':'EMP0002123','password':'fixture-employee-1234'})['accessToken']
 tracking=request('workflow');assert tracking['linked'] and not tracking['organization']
 assert 'gross' not in json.dumps(tracking).lower() and 'netPay' not in json.dumps(tracking)
 request('payroll-review',expected=403)
 request('payroll-review/'+runid,expected=403)
 request('payroll-delegates',expected=403)
 request('manage/tasks/'+taskid+'/comments',{'text':'Unauthorized'},403)
finally:token=original_token
print('PASS employee workflow access, unpublished amount privacy, approval/delegation denial and other-task comment denial.')
