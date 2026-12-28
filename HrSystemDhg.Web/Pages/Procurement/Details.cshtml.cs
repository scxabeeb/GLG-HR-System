using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize]
[RequestSizeLimit(6*1024*1024)]
public class DetailsModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 public ProcurementRequest RequestRecord {get;private set;}=new();
 public List<ProcurementQuote> Quotes=[];public ProcurementOrder? Order;
 public List<ProcurementReceipt> Receipts=[];public List<ProcurementInvoice> Invoices=[];public List<ProcurementEvent> History=[];
 public List<ProcurementSupplier> Suppliers=[];public List<StockWarehouse> Warehouses=[];public List<StockItem> StockItems=[];
 public List<DocumentRow> Documents=[];public record DocumentRow(int Id,string Name,string Category,DateTime UploadedUtc);
 public Dictionary<string,string> People=[];
 public string[] AvailableDecisions {get;private set;}=[];
 public string[] AvailableInvoiceDecisions=>Invoices.Count==0?[]:(Role("Finance")?new[]{"Match","Paid","Cancel"}:Array.Empty<string>()).Concat(Role("General Secretary")?new[]{"Authorize","Return"}:Array.Empty<string>()).ToArray();
 public bool CanAction(string name)=>RequestRecord.Id>0&&(name switch{
  "OnPostDecisionAsync"=>AvailableDecisions.Length>0,
  "OnPostHeaderAsync" or "OnPostLineAsync" or "OnPostDeleteLineAsync"=>CanEdit&&RequestRecord.Status is "Draft" or "Returned",
  "OnPostQuoteAsync" or "OnPostPriceAsync" or "OnPostAwardAsync" or "OnPostQuoteImportAsync" or "OnGetQuoteSampleAsync"=>RequestRecord.Status=="Sourcing",
  "OnPostOrderAsync"=>RequestRecord.Status=="Approved","OnPostReceiveAsync"=>RequestRecord.Status is "Ordered" or "PartReceived",
  "OnPostInvoiceAsync" or "OnPostInvoiceImportAsync" or "OnGetInvoiceSampleAsync"=>Order!=null&&RequestRecord.Status is not ("Closed" or "Cancelled"),
  "OnPostInvoiceDecisionAsync"=>Invoices.Any(i=>i.Status is not ("Paid" or "Cancelled")),"OnGetOrderAsync"=>Order!=null,"OnGetDocumentAsync"=>Documents.Count>0,_=>true});
 public bool CanEdit=>RequestRecord.RequesterId==Db.ActorId||User.IsInRole("Admin");
 public bool Role(params string[] roles)=>ProcurementPolicy.Role(User,roles);
 public async Task<IActionResult> OnGetAsync(int id){await Flow.Gate("procurement.requests");var record=await Db.ProcurementRequests.AsNoTracking().Include(r=>r.Lines).SingleOrDefaultAsync(r=>r.Id==id);if(record==null)return NotFound();RequestRecord=record;AvailableDecisions=ProcurementPolicy.Decisions(User,record,Db.ActorId,await new ModuleAccess(Db).BlockedAsync());
  Quotes=await Db.ProcurementQuotes.AsNoTracking().Include(q=>q.Lines).Where(q=>q.RequestId==id).ToListAsync();Order=await Db.ProcurementOrders.AsNoTracking().Include(o=>o.Lines).SingleOrDefaultAsync(o=>o.RequestId==id);
  if(Order!=null){Receipts=await Db.ProcurementReceipts.AsNoTracking().Include(r=>r.Lines).Where(r=>r.OrderId==Order.Id).ToListAsync();Invoices=await Db.ProcurementInvoices.AsNoTracking().Where(i=>i.OrderId==Order.Id).ToListAsync();}
  History=await Db.ProcurementEvents.AsNoTracking().Where(e=>e.RequestId==id).OrderByDescending(e=>e.Id).ToListAsync();Suppliers=await Db.ProcurementSuppliers.OrderBy(s=>s.Name).ToListAsync();StockItems=await Db.StockItems.Where(s=>s.Active).OrderBy(s=>s.Name).ToListAsync();Warehouses=await Db.StockWarehouses.Where(w=>w.Active&&w.BranchId==record.BranchId).ToListAsync();
  Documents=await Db.ProcurementDocuments.Where(d=>d.RequestId==id).Select(d=>new DocumentRow(d.Id,d.Name,d.Category,d.UploadedUtc)).ToListAsync();var actors=History.Select(h=>h.ActorId).Append(record.RequesterId).Distinct().ToArray();People=await Db.Users.Where(u=>actors.Contains(u.Id)).Select(u=>new{u.Id,Name=Db.Employees.Where(e=>e.Id==u.EmployeeId).Select(e=>e.FullName).FirstOrDefault()??u.UserName??"Officer"}).ToDictionaryAsync(u=>u.Id,u=>u.Name);return Page();
 }
 IActionResult Back()=>RedirectToPage(new{id=RequestRecord.Id});
 public Task<IActionResult> OnPostHeaderAsync(int requestId,string title,string justification,string budgetCode,DateTime needBy,string priority)=>Save(()=>Flow.Header(requestId,title,justification,budgetCode,needBy,priority),route:new{id=requestId});
 public Task<IActionResult> OnPostLineAsync(int requestId,int? itemId,string description,string unit,decimal quantity,decimal estimate,int? lineId)=>Save(()=>Flow.AddLine(requestId,itemId,description,unit,quantity,estimate,lineId),route:new{id=requestId});
 public Task<IActionResult> OnPostDeleteLineAsync(int requestId,int lineId)=>Save(()=>Flow.DeleteLine(requestId,lineId),route:new{id=requestId});
 public Task<IActionResult> OnPostDecisionAsync(int requestId,string action,string? note)=>Save(()=>Flow.Decide(requestId,action,note),route:new{id=requestId});
 public Task<IActionResult> OnPostQuoteAsync(int requestId,int supplierId,string reference,DateTime validUntil,int deliveryDays,decimal freight,string? terms)=>Save(()=>Flow.AddQuote(requestId,supplierId,reference,validUntil,deliveryDays,freight,terms),route:new{id=requestId});
 public Task<IActionResult> OnPostPriceAsync(int requestId,int quoteId,int requestLineId,decimal unitPrice,decimal taxPercent)=>Save(()=>Flow.Price(requestId,quoteId,requestLineId,unitPrice,taxPercent),route:new{id=requestId});
 public Task<IActionResult> OnPostAwardAsync(int requestId,int quoteId,string reason,string? waiver)=>Save(()=>Flow.Award(requestId,quoteId,reason,waiver),route:new{id=requestId});
 public Task<IActionResult> OnPostOrderAsync(int requestId,DateTime deliveryDue)=>Save(()=>Flow.Issue(requestId,deliveryDue),route:new{id=requestId});
 public Task<IActionResult> OnPostReceiveAsync(int requestId,int orderLineId,int warehouseId,decimal accepted,decimal rejected,DateTime receivedDate,string deliveryNote,string? notes,Guid operationKey)=>Save(()=>Flow.Receive(requestId,orderLineId,warehouseId,accepted,rejected,receivedDate,deliveryNote,notes,operationKey),route:new{id=requestId});
 public Task<IActionResult> OnPostInvoiceAsync(int requestId,string number,DateTime date,DateTime due,decimal amount,int? invoiceId)=>Save(()=>Flow.Invoice(requestId,number,date,due,amount,invoiceId),route:new{id=requestId});
 public Task<IActionResult> OnPostInvoiceDecisionAsync(int requestId,int invoiceId,string action,string? note,DateTime? paidDate)=>Save(()=>Flow.InvoiceDecision(requestId,invoiceId,action,note,paidDate),route:new{id=requestId});
 public Task<IActionResult> OnPostDocumentAsync(int requestId,string category,IFormFile? upload)=>Save(async()=>{
  await Flow.Gate("procurement.requests");var r=await Flow.Request(requestId);if(r.RequesterId!=Db.ActorId&&!Db.ProcurementWorker)throw new UnauthorizedAccessException();
  if(upload==null||upload.Length<=0||upload.Length>5*1024*1024)throw new InvalidOperationException("Choose a PDF, JPEG or PNG document up to 5 MB.");var ext=Path.GetExtension(upload.FileName).ToLowerInvariant();using var memory=new MemoryStream();await upload.CopyToAsync(memory);var content=memory.ToArray();
  var type=ext==".pdf"&&content.AsSpan().StartsWith("%PDF-"u8)?"application/pdf":ext is ".jpg" or ".jpeg"&&content.Length>3&&content[0]==255&&content[1]==216?"image/jpeg":ext==".png"&&content.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10})?"image/png":throw new InvalidOperationException("The file type does not match an allowed PDF/JPEG/PNG document.");
  Db.ProcurementDocuments.Add(new(){RequestId=requestId,Name=ProcurementService.Text(Path.GetFileName(upload.FileName),255,"filename"),Category=ProcurementService.Text(category,50,"document category"),ContentType=type,Content=content,UploadedBy=Db.ActorId!});Flow.Event(r,"Document uploaded",category);
 },route:new{id=requestId});
 public async Task<IActionResult> OnGetDocumentAsync(int documentId,bool download=false){await Flow.Gate("procurement.requests");var d=await Db.ProcurementDocuments.SingleOrDefaultAsync(d=>d.Id==documentId);if(d==null)return NotFound();Response.Headers["X-Content-Type-Options"]="nosniff";Response.Headers.CacheControl="no-store";return download?File(d.Content,d.ContentType,d.Name):File(d.Content,d.ContentType);}
 public async Task<IActionResult> OnGetOrderAsync(int id,string format="pdf"){
  await Flow.Gate("procurement.requests");var r=await Db.ProcurementRequests.SingleOrDefaultAsync(r=>r.Id==id);if(r==null)return NotFound();var o=await Db.ProcurementOrders.Include(o=>o.Lines).SingleOrDefaultAsync(o=>o.RequestId==id);if(o==null)return NotFound();
  var rows=new List<string[]>{new[]{"Purchase order",$"PO{o.Id:000000}","Supplier",o.SupplierName},new[]{"Request",$"PR{r.Id:000000}","Currency",o.Currency},new[]{"Description","Qty / unit","Unit price / tax %","Line total"}};rows.AddRange(o.Lines.Select(l=>new[]{l.Description,$"{l.Quantity:0.####} {l.Unit}",$"{l.UnitPrice:N2} / {l.TaxPercent:0.##}%",ProcurementService.Money(l.Quantity*l.UnitPrice*(1+l.TaxPercent/100)).ToString("N2")}));rows.Add(["Freight",o.Freight.ToString("N2"),"Total",o.Total.ToString("N2")]);return ExportService.Report(rows,$"PO{o.Id:000000}",format);
 }

 const string QuoteCsv="SupplierId,Reference,ValidUntil,DeliveryDays,Freight,Terms,RequestLineId,UnitPrice,TaxPercent";
 public async Task<IActionResult> OnGetQuoteSampleAsync(int requestId){await Flow.Gate("procurement.sourcing","Procurement");var r=await Flow.Request(requestId);return RegistrationCsv.Download("quotation-sample",QuoteCsv,[new object?[]{1,"SUPPLIER-QUOTE",BusinessClock.Today.AddDays(30),7,0,"Delivery terms",r.Lines.FirstOrDefault()?.Id,10,0}]);}
 public Task<IActionResult> OnPostQuoteImportAsync(int requestId,IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,QuoteCsv,row=>Save(async()=>{await Flow.AddQuote(requestId,row.Get<int>("SupplierId"),row.Get<string>("Reference"),row.Get<DateTime>("ValidUntil"),row.Get<int>("DeliveryDays"),row.Get<decimal>("Freight"),row.Optional("Terms"));await Db.SaveChangesAsync();var supplier=row.Get<int>("SupplierId");var quote=await Db.ProcurementQuotes.SingleAsync(q=>q.RequestId==requestId&&q.SupplierId==supplier);await Flow.Price(requestId,quote.Id,row.Get<int>("RequestLineId"),row.Get<decimal>("UnitPrice"),row.Get<decimal>("TaxPercent"));}),()=>RedirectToPage(new{id=requestId}));
 public async Task<IActionResult> OnGetInvoiceSampleAsync(int requestId){await Flow.Gate("procurement.invoices","Procurement","Finance");await Flow.Request(requestId);return RegistrationCsv.Download("supplier-invoice-sample","Number,Date,Due,Amount",[new object?[]{"INV001",BusinessClock.Today,BusinessClock.Today.AddDays(30),100}]);}
 public Task<IActionResult> OnPostInvoiceImportAsync(int requestId,IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,"Number,Date,Due,Amount",row=>Save(()=>Flow.Invoice(requestId,row.Get<string>("Number"),row.Get<DateTime>("Date"),row.Get<DateTime>("Due"),row.Get<decimal>("Amount"))),()=>RedirectToPage(new{id=requestId}));
}
