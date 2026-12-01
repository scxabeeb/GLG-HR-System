# Executes inside check-native-admin.py's private, disposable MySQL fixture only.
assert 'native_admin_fixture' in env['ConnectionStrings__DefaultConnection']
import uuid
employee=int(sql('SELECT Id FROM Employees LIMIT 1'))
for audience,extra in [('individual',{'EmployeeIds':[employee]}),('group',{'EmployeeIds':[employee,employee]}),('department',{'DepartmentId':dept}),('all',{})]:
 batch=str(uuid.uuid4());values={'BatchId':batch,'Audience':audience,'Message':'Synthetic fixture only',**extra}
 before=int(sql('SELECT COUNT(*) FROM OperationsNotifications'))
 action('staff-messages','OnPostSendAsync',values)
 assert sql("SELECT RecipientCount FROM StaffMessageBatches WHERE Id='"+batch+"'")=='1'
 action('staff-messages','OnPostSendAsync',values)
 assert int(sql('SELECT COUNT(*) FROM OperationsNotifications'))==before+1,'Repeated submit duplicated notices'
action('staff-messages','OnPostSendAsync',{'Audience':'individual','EmployeeIds':[],'Message':'Invalid'},400)
action('staff-messages','OnPostSendAsync',{'Audience':'group','EmployeeIds':[999999],'Message':'Invalid'},400)
action('staff-messages','OnPostSendAsync',{'Audience':'all','Message':'No external sends','WhatsApp':True},400)
from xml.sax.saxutils import escape
worker=p/'messages-check';worker.mkdir()
project=escape(str(root/'HrSystemDhg.Web/HrSystemDhg.Web.csproj'))
(worker/'check.csproj').write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><ProjectReference Include="{project}" /></ItemGroup></Project>')
shutil.copyfile(root/'scripts/fixtures/staff-messages.cs',worker/'Program.cs')
worker_env=os.environ.copy();worker_env['STAFF_FIXTURE_CONNECTION']=env['ConnectionStrings__DefaultConnection']
subprocess.run(['dotnet','run','--project',str(worker/'check.csproj'),'-p:NuGetAudit=false'],env=worker_env,check=True)
print('PASS staff message audiences, current department membership, invalid recipients, idempotent submit, inbox fallback and external-send configuration guard. No external messages sent.')
