assert 'native_admin_fixture' in env['ConnectionStrings__DefaultConnection']
from xml.sax.saxutils import escape
import datetime,uuid,zoneinfo,concurrent.futures
worker=p/'procurement-check';worker.mkdir();project=escape(str(root/'HrSystemDhg.Web/HrSystemDhg.Web.csproj'))
(worker/'check.csproj').write_text(f'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><ProjectReference Include="{project}" /></ItemGroup></Project>')
shutil.copyfile(root/'scripts/fixtures/procurement-users.cs',worker/'Program.cs');worker_env=os.environ.copy();worker_env['RELEASE_FIXTURE_CONNECTION']=env['ConnectionStrings__DefaultConnection'];subprocess.run(['dotnet','run','--project',str(worker/'check.csproj'),'-p:NuGetAudit=false'],env=worker_env,check=True)
admin_token=token;tokens={'admin':token};today=datetime.datetime.now(zoneinfo.ZoneInfo('Africa/Mogadishu')).date();date=today.isoformat();future=(today+datetime.timedelta(days=30)).isoformat()
for name in ['management','procurement','finance','secretary','mayor','stores','hr']:tokens[name]=request('auth/login',{'username':'proc-'+name,'password':'proc-fixture-123'},auth=False)['accessToken']
tokens['employee']=request('auth/login',{'username':'EMP0001','password':'EMP0001123'},auth=False)['accessToken'];token=tokens['employee'];tokens['employee']=request('auth/password',{'current':'EMP0001123','password':'proc-employee-123'})['accessToken']
def use(name):
 global token
 token=tokens[name]
def call(key,method,values,expected=200):return action('proc-'+key,method,values,expected)
def decide(who,act,expected=200):
 use(who);return call('details','OnPostDecisionAsync',{'requestId':rid,'action':act,'note':'Fixture decision reason'},expected)
try:
 use('admin');call('settings','OnPostPolicyAsync',{'minimumQuotes':2,'mayorThreshold':0,'requireBudget':True})
 call('settings','OnPostBudgetAsync',{'branchId':b,'year':today.year,'currency':'USD','allocation':100,'reference':'Council budget fixture'})
 call('stock','OnPostItemAsync',{'sku':'PROC-ITEM','name':'Printer supplies','unit':'box','category':'Office','reorderLevel':2,'active':True});item=int(sql("SELECT Id FROM StockItems WHERE Sku='PROC-ITEM'"))
 for code in ['PWH1','PWH2']:call('stock','OnPostWarehouseAsync',{'branchId':b,'code':code,'name':code,'active':True})
 wh1=int(sql("SELECT Id FROM StockWarehouses WHERE Code='PWH1'"));wh2=int(sql("SELECT Id FROM StockWarehouses WHERE Code='PWH2'"))
 use('procurement')
 for code in ['PSUP1','PSUP2']:call('suppliers','OnPostSaveAsync',{'code':code,'name':code,'contact':'Vendor contact','phone':'+252615000000','active':True})
 supplier1=int(sql("SELECT Id FROM ProcurementSuppliers WHERE Code='PSUP1'"));supplier2=int(sql("SELECT Id FROM ProcurementSuppliers WHERE Code='PSUP2'"))
 use('employee');call('requests','OnPostCreateAsync',{'branchId':a,'title':'Wrong office','justification':'Branch restriction test','currency':'USD','budgetCode':'OFFICE','needBy':date,'priority':'Normal'},400)
 call('requests','OnPostCreateAsync',{'branchId':b,'departmentId':dept,'title':'Procurement fixture','justification':'Office supplies for service delivery','currency':'USD','budgetCode':'OFFICE','needBy':date,'priority':'Normal'})
 rid=int(sql("SELECT Id FROM ProcurementRequests WHERE Title='Procurement fixture'"));call('details','OnPostLineAsync',{'requestId':rid,'itemId':item,'description':'Printer supplies','unit':'box','quantity':10,'estimate':10})
 line=int(sql('SELECT Id FROM ProcurementLines WHERE RequestId='+str(rid)))
 decide('employee','Submit');decide('employee','DepartmentApprove',403);decide('mayor','MayorApprove',400);decide('management','DepartmentApprove')
 decide('procurement','SubmitFinance',400)
 for supplier,price,tax in [(supplier1,10,5),(supplier2,12,0)]:
  use('procurement');call('details','OnPostQuoteAsync',{'requestId':rid,'supplierId':supplier,'reference':'Q-'+str(supplier),'validUntil':future,'deliveryDays':7,'freight':0});qid=int(sql('SELECT Id FROM ProcurementQuotes WHERE RequestId='+str(rid)+' AND SupplierId='+str(supplier)))
  call('details','OnPostPriceAsync',{'requestId':rid,'quoteId':qid,'requestLineId':line,'unitPrice':price,'taxPercent':tax})
 quote=int(sql('SELECT Id FROM ProcurementQuotes WHERE RequestId='+str(rid)+' AND SupplierId='+str(supplier1)))
 use('employee');call('details','OnPostAwardAsync',{'requestId':rid,'quoteId':quote,'reason':'Unauthorized'},403)
 use('procurement');call('details','OnPostAwardAsync',{'requestId':rid,'quoteId':quote,'reason':'Best compliant value'})
 decide('procurement','SubmitFinance');decide('finance','FinanceApprove',400)
 assert sql('SELECT Status FROM ProcurementRequests WHERE Id='+str(rid))=='FinanceReview'
 use('admin');call('settings','OnPostBudgetAsync',{'branchId':b,'year':today.year,'currency':'USD','allocation':1000,'reference':'Approved budget increase'})
 decide('finance','FinanceApprove');decide('secretary','SecretaryApprove')
 use('procurement');call('details','OnPostOrderAsync',{'requestId':rid,'deliveryDue':future},400)
 decide('mayor','MayorApprove');use('procurement');call('details','OnPostOrderAsync',{'requestId':rid,'deliveryDue':future});call('details','OnPostOrderAsync',{'requestId':rid,'deliveryDue':future},400)
 order=int(sql('SELECT Id FROM ProcurementOrders WHERE RequestId='+str(rid)));oline=int(sql('SELECT Id FROM ProcurementOrderLines WHERE OrderId='+str(order)))
 call('details','OnPostInvoiceAsync',{'requestId':rid,'number':'PROC-INV1','date':date,'due':future,'amount':105})
 invoice=int(sql("SELECT Id FROM ProcurementInvoices WHERE Number='PROC-INV1'"))
 use('finance');call('details','OnPostInvoiceDecisionAsync',{'requestId':rid,'invoiceId':invoice,'action':'Match'},400)
 use('stores');receipt={'requestId':rid,'orderLineId':oline,'warehouseId':wh1,'accepted':4,'rejected':1,'receivedDate':date,'deliveryNote':'DN001','operationKey':str(uuid.uuid4())}
 call('details','OnPostReceiveAsync',receipt);call('details','OnPostReceiveAsync',receipt)
 assert sql('SELECT SUM(Quantity) FROM StockMovements WHERE WarehouseId='+str(wh1))=='4.0000'
 call('details','OnPostReceiveAsync',{**receipt,'accepted':7,'rejected':0,'operationKey':str(uuid.uuid4())},400)
 call('details','OnPostReceiveAsync',{**receipt,'accepted':6,'rejected':0,'operationKey':str(uuid.uuid4())})
 assert sql('SELECT Status FROM ProcurementRequests WHERE Id='+str(rid))=='Received'
 decide('procurement','Close',400)
 use('finance');call('details','OnPostInvoiceDecisionAsync',{'requestId':rid,'invoiceId':invoice,'action':'Paid','note':'PAY1','paidDate':date},400)
 call('details','OnPostInvoiceDecisionAsync',{'requestId':rid,'invoiceId':invoice,'action':'Match'})
 use('secretary');call('details','OnPostInvoiceDecisionAsync',{'requestId':rid,'invoiceId':invoice,'action':'Authorize','note':'Payment authorized'})
 use('finance');call('details','OnPostInvoiceDecisionAsync',{'requestId':rid,'invoiceId':invoice,'action':'Paid','note':'BANK-REF-001','paidDate':date})
 decide('procurement','Close')
 use('stores');call('stock','OnPostMoveAsync',{'warehouseId':wh1,'itemId':item,'kind':'Transfer','quantity':2,'destination':wh2,'reference':'Transfer to satellite store','operationKey':str(uuid.uuid4())})
 issue={'warehouseId':wh1,'itemId':item,'kind':'Issue','quantity':2,'departmentId':dept,'reference':'Office issue','operationKey':str(uuid.uuid4())};call('stock','OnPostMoveAsync',issue);call('stock','OnPostMoveAsync',issue)
 call('stock','OnPostMoveAsync',{**issue,'quantity':100,'operationKey':str(uuid.uuid4())},400)
 assert sql('SELECT SUM(Quantity) FROM StockMovements WHERE WarehouseId='+str(wh1))=='6.0000'
 call('stock','OnPostMoveAsync',{'warehouseId':wh1,'itemId':item,'kind':'Adjustment','quantity':-1,'reference':'Unauthorized','operationKey':str(uuid.uuid4())},403)
 use('admin');call('stock','OnPostMoveAsync',{'warehouseId':wh1,'itemId':item,'kind':'Adjustment','quantity':-1,'reference':'Approved count correction','operationKey':str(uuid.uuid4())})
 use('stores')
 def concurrent_issue(_):
  try:call('stock','OnPostMoveAsync',{**issue,'quantity':4,'operationKey':str(uuid.uuid4())});return 200
  except AssertionError as error:
   assert "400" in str(error),error
   return 400
 with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:codes=list(pool.map(concurrent_issue,range(2)))
 assert sorted(codes)==[200,400],codes
 assert sql('SELECT SUM(Quantity) FROM StockMovements WHERE WarehouseId='+str(wh1))=='1.0000'
 vehicle=int(sql("SELECT Id FROM FleetVehicles WHERE Plate='FIX-001'"));employee=int(sql("SELECT EmployeeId FROM AspNetUsers WHERE UserName='EMP0001'"))
 call('dispatch','OnPostSaveAsync',{'branchId':b,'requestId':rid,'vehicleId':vehicle,'driverId':employee,'title':'Deliver office supplies','destination':'Branch office','expectedDate':future})
 dispatch=int(sql("SELECT Id FROM LogisticsDispatches WHERE Title='Deliver office supplies'"))
 call('dispatch','OnPostStatusAsync',{'id':dispatch,'action':'Deliver','proof':'Recipient'},400)
 call('dispatch','OnPostStatusAsync',{'id':dispatch,'action':'Dispatch'});call('dispatch','OnPostStatusAsync',{'id':dispatch,'action':'Deliver','proof':'Signed by branch officer'})
 use('employee');png='iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aL1sAAAAASUVORK5CYII='
 call('details','OnPostDocumentAsync',{'requestId':rid,'category':'Delivery proof','upload.data':png,'upload.name':'proof.png','upload.type':'image/png'})
 doc=int(sql('SELECT Id FROM ProcurementDocuments WHERE RequestId='+str(rid)))
 document=call('details','OnGetDocumentAsync',{'documentId':doc,'download':True});assert base64.b64decode(document['data']).startswith(b'\x89PNG')
 use('admin');call('requests','OnPostCreateAsync',{'branchId':b,'title':'Private procurement fixture','justification':'Other requester record','currency':'USD','budgetCode':'OFFICE','needBy':date,'priority':'Normal'});private=int(sql("SELECT Id FROM ProcurementRequests WHERE Title='Private procurement fixture'"))
 use('employee');own=request('admin/proc-requests/load',{'values':{}});assert all(x['RequesterId']==sql("SELECT Id FROM AspNetUsers WHERE UserName='EMP0001'") for x in own['records']['Items'])
 private_page=request('admin/proc-details/load',{'values':{'id':private}});assert private_page['records']['RequestRecord']['Id']==0
 use('finance');report=request('admin/proc-reports/load',{'values':{'Report':'Invoices','format':'pdf'}});assert base64.b64decode(report['data']).startswith(b'%PDF')
 use('procurement');actor=sql("SELECT Id FROM AspNetUsers WHERE UserName='proc-procurement'");sql("INSERT INTO UserModuleRestrictions(UserId,Module) VALUES('"+actor+"','procurement.sourcing')")
 call('details','OnPostPriceAsync',{'requestId':rid,'quoteId':quote,'requestLineId':line,'unitPrice':1,'taxPercent':0},403)
 sql("DELETE FROM UserModuleRestrictions WHERE UserId='"+actor+"'")
 use('procurement');csv='Code,Name,Contact,Phone,Email,TaxNumber,Address\nROLLBACK1,Temporary supplier,Contact,+252615000000,,,Office\nPSUP1,Duplicate supplier,Contact,+252615000000,,,Office\n'
 assert csv.count(chr(10))==3
 call('suppliers','OnPostImportAsync',{'upload.data':base64.b64encode(csv.encode()).decode(),'upload.name':'suppliers.csv','upload.type':'text/csv'})
 assert sql("SELECT COUNT(*) FROM ProcurementSuppliers WHERE Code='ROLLBACK1'")=='0','CSV partially committed'
 use('finance');call('settings','OnPostPolicyAsync',{'minimumQuotes':1,'mayorThreshold':0,'requireBudget':False},403)
 use('stores');actor=sql("SELECT Id FROM AspNetUsers WHERE UserName='proc-stores'");sql("INSERT INTO UserBranchScopes(UserId,BranchId) VALUES('"+actor+"',"+str(a)+")")
 scoped=request('admin/proc-details/load',{'values':{'id':rid}});assert scoped['records']['RequestRecord']['Id']==0
 sql("DELETE FROM UserBranchScopes WHERE UserId='"+actor+"'")
 use('hr');call('requests','OnPostCreateAsync',{'branchId':b,'title':'HR request without employee profile','justification':'Office requisition from a work role','currency':'USD','budgetCode':'OFFICE','needBy':date,'priority':'Normal'})
 assert sql("SELECT COUNT(*) FROM ProcurementRequests WHERE Title='HR request without employee profile'")=='1'
 assert int(sql('SELECT COUNT(*) FROM ProcurementEvents WHERE RequestId='+str(rid)))>15
 assert int(sql('SELECT COUNT(*) FROM OperationsNotifications WHERE ProcurementRequestId='+str(rid)))>0
 if os.environ.get('DHG_PROCUREMENT_DESIGN')=='1':
  browser_env=os.environ.copy();browser_env.update({'E2E_BASE':'http://127.0.0.1:5198','E2E_PASSWORD':password+'changed','E2E_REQUEST':str(rid)});subprocess.run(['node',str(root/'scripts/check-procurement-design.cjs')],env=browser_env,check=True)
 use('employee');request('auth/password',{'current':'proc-employee-123','password':'EMP0001123'})
 print('PASS full procurement approval/budget/quote/order/receipt/invoice/payment cycle, stock replay and concurrency protections, delivery, documents, private requests, PDF reports and submenu denial.')
finally:token=admin_token
