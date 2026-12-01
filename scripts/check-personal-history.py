assert 'native_admin_fixture' in env['ConnectionStrings__DefaultConnection']
from xml.sax.saxutils import escape
worker=p/'history-check';worker.mkdir()
project=escape(str(root/'HrSystemDhg.Web/HrSystemDhg.Web.csproj'))
(worker/'check.csproj').write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><ProjectReference Include="{project}" /></ItemGroup></Project>')
shutil.copyfile(root/'scripts/fixtures/personal-history.cs',worker/'Program.cs')
worker_env=os.environ.copy();worker_env['RELEASE_FIXTURE_CONNECTION']=env['ConnectionStrings__DefaultConnection']
subprocess.run(['dotnet','run','--project',str(worker/'check.csproj'),'-p:NuGetAudit=false'],env=worker_env,check=True)
admin_token=token
try:
 token=request('auth/login',{'username':'EMP0001','password':'EMP0001123'},auth=False)['accessToken']
 token=request('auth/password',{'current':'EMP0001123','password':'history-fixture-123'})['accessToken']
 for section,total in [('tasks',601),('attendance',601),('meetings',35),('payroll',25)]:
  page1=request('history/'+section);assert page1['total']==total and page1['pageSize']==20 and len(page1['items'])==20,(section,page1)
  page2=request('history/'+section+'?page=2');assert not {x['id'] for x in page1['items']}&{x['id'] for x in page2['items']}
  last=request('history/'+section+'?page=999999');assert last['page']==last['totalPages'] and last['items']
  assert all('Private other' not in str(x) for x in page1['items'])
 if os.environ.get('DHG_HISTORY_DESIGN')=='1':subprocess.run(['node',str(root/'scripts/check-personal-lists.cjs')],check=True)
 assert request('history/tasks?page=26')['items'], 'Older than the previous 500-record cap must remain accessible'
 assert request('history/tasks?search=History%20task%20600')['total']==1
 assert request('history/tasks?status=Done')['total']==0
 assert request('history/attendance?from=2024-01-01&to=2024-01-02')['total']==2
 assert request('history/attendance?from=2024-01-01&to=2024-01-02&status=Present')['total']==1
 assert request('history/meetings?from=2024-01-01&to=2024-01-01')['total']==1
 assert request('history/payroll?from=2024-01-15&to=2024-01-16')['total']==1
 assert request('history/payroll?from=2026-02-01&to=2026-02-28')['total']==0, 'Draft/unpublished payslip leaked'
 assert request('history/tasks?pageSize=200')['pageSize']==200
 assert request('history/tasks?pageSize=99999')['pageSize']==20
 request('history/tasks?from=2025-02-01&to=2024-01-01',expected=400)
 request('history/tasks?status=Invalid',expected=400)
 request('history/unknown',expected=404)
 person=sql("SELECT Id FROM AspNetUsers WHERE UserName='EMP0001'")
 sql("INSERT INTO UserModuleRestrictions(UserId,Module) VALUES('"+person+"','tasks.mine')")
 request('history/tasks',expected=403)
 sql("DELETE FROM UserModuleRestrictions WHERE UserId='"+person+"'")
 token=request('auth/password',{'current':'history-fixture-123','password':'EMP0001123'})['accessToken']
finally:token=admin_token
print('PASS full-history pagination beyond 500, stable pages, own-record privacy, published-only payroll, EAT date boundaries, filters and menu denials.')
