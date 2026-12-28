# Disposable DB only; exercise one employee with different assigned work roles.
assert 'native_admin_fixture' in env['ConnectionStrings__DefaultConnection']
import http.cookiejar,urllib.parse,html.parser
class LoginInputs(html.parser.HTMLParser):
 def __init__(self):super().__init__();self.values={}
 def handle_starttag(self,tag,attrs):
  a=dict(attrs)
  if tag=='input' and a.get('name'):self.values[a['name']]=a.get('value','')
def web_session():
 opener=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
 url='http://127.0.0.1:5198/Identity/Account/Login'
 parser=LoginInputs();parser.feed(opener.open(url).read().decode())
 data={'Username':'EMP0001','Password':'role-fixture-123','__RequestVerificationToken':parser.values['__RequestVerificationToken']}
 opener.open(url,urllib.parse.urlencode(data).encode()).read()
 return opener
def web_check(opener,path,expected=200):
 try:
  response=opener.open('http://127.0.0.1:5198'+path)
  status=403 if 'denied' in response.url.lower() else response.status
 except urllib.error.HTTPError as error:status=error.code
 assert status==expected,(path,status,expected)
admin_token=token
person=sql("SELECT Id FROM AspNetUsers WHERE UserName='EMP0001'")
def role_login(role):
 global token
 sql("DELETE FROM AspNetUserRoles WHERE UserId='"+person+"' AND RoleId IN (SELECT Id FROM AspNetRoles WHERE Name<>'Employee')")
 if role:sql("INSERT INTO AspNetUserRoles(UserId,RoleId) SELECT '"+person+"',Id FROM AspNetRoles WHERE Name='"+role+"'")
 token=request('auth/login',{'username':'EMP0001','password':'role-fixture-123'},auth=False)['accessToken']
 return {row['key'] for row in request('admin/catalog')}
try:
 token=request('auth/login',{'username':'EMP0001','password':'EMP0001123'},auth=False)['accessToken']
 token=request('auth/password',{'current':'EMP0001123','password':'role-fixture-123'})['accessToken']
 hr=role_login('HR')
 assert {'branches','departments','employees','register','salary','attendance','reports','devices','rules','leave-types'}<=hr
 assert not {'users','roles','settings','automation','fleet'}&hr
 assert request('auth/me')['canOpenWorkspace']
 web=web_session()
 for page in ['/Admin/Organization','/Admin/OrgEdit?Kind=Branch','/Hr/Employees','/Hr/Register','/Hr/Salary']:web_check(web,page)
 web_check(web,'/Admin/Users',403)
 action('branches','OnPostAsync',{'Name':'HR Office','Code':'HR1','Timezone':'Africa/Mogadishu','Active':True})
 request('admin/users/load',{'values':{}},403)
 request('admin/fleet/load',{'values':{}},403)
 sql("INSERT INTO UserModuleRestrictions(UserId,Module) VALUES('"+person+"','people.organization')")
 assert 'branches' not in {row['key'] for row in request('admin/catalog')}
 action('branches','OnPostAsync',{'Name':'Denied','Code':'DENY'},403)
 web_check(web,'/Admin/OrgEdit?Kind=Branch',403)
 sql("DELETE FROM UserModuleRestrictions WHERE UserId='"+person+"'")
 sql("INSERT INTO AspNetRoles(Id,Name,NormalizedName) VALUES('custom-hr','Office HR','OFFICE HR')")
 sql("INSERT INTO AspNetRoleClaims(RoleId,ClaimType,ClaimValue) VALUES('custom-hr','garowe:base-role','HR'),('custom-hr','garowe:menu-deny','attendance.rules')")
 custom=role_login('Office HR');assert {'branches','register','salary'}<=custom and 'rules' not in custom
 request('admin/rules/load',{'values':{}},403)
 finance=role_login('Finance');assert {'salary','payroll','reports'}<=finance and 'register' not in finance
 request('admin/salary/load',{'values':{}})
 request('admin/reports/load',{'values':{'Report':'Employees'}},403)
 request('admin/reports/load',{'values':{'Report':'Salary'}})
 web=web_session();web_check(web,'/Hr/Salary');web_check(web,'/Reports?report=Salary');web_check(web,'/Reports?report=Employees',403)
 management=role_login('Management');assert {'fleet','fleet-trips','assets','attendance','leave','reports'}<=management and 'register' not in management
 secretary=role_login('General Secretary');assert {'payroll','leave','fleet'}<=secretary and 'users' not in secretary
 mayor=role_login('Mayor');assert {'payroll','leave','fleet'}<=mayor and 'users' not in mayor
 sql("DELETE FROM AspNetUserRoles WHERE UserId='"+person+"' AND RoleId IN (SELECT Id FROM AspNetRoles WHERE Name<>'Employee')")
 token=request('auth/login',{'username':'EMP0001','password':'role-fixture-123'},auth=False)['accessToken']
 assert {r['key'] for r in request('admin/catalog')}=={'proc-requests','proc-details'}
 request('admin/register/action/OnPostAsync',{'values':{}},403)
 token=request('auth/password',{'current':'role-fixture-123','password':'EMP0001123'})['accessToken']
finally:token=admin_token
print('PASS employee HR registration, Finance reports, Management/Secretary/Mayor workspaces, explicit menu denial and Employee-only denial.')
