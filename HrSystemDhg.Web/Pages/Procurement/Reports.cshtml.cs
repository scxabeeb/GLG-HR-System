using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize(Roles="Admin,Procurement,Stores,Logistics,Finance,Management")]
public class ReportsModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 [BindProperty(SupportsGet=true)]public string Report{get;set;}="Requests";
 [BindProperty(SupportsGet=true)]public int? BranchId{get;set;}
 [BindProperty(SupportsGet=true)]public string? Status{get;set;}
 [BindProperty(SupportsGet=true)]public DateTime? From{get;set;}
 [BindProperty(SupportsGet=true)]public DateTime? To{get;set;}
 public List<string[]> Rows=[];
 public async Task<IActionResult> OnGetAsync(string? format){await Flow.Gate("procurement.reports","Procurement","Stores","Logistics","Finance","Management");if(From>To||From?.Year is <1900 or >9998||To?.Year is <1900 or >9998)return BadRequest("Choose a valid date range.");
  var requests=Db.ProcurementRequests.AsNoTracking();if(BranchId.HasValue)requests=requests.Where(r=>r.BranchId==BranchId);if(!string.IsNullOrWhiteSpace(Status))requests=requests.Where(r=>r.Status==Status);if(From.HasValue){var start=OperationsPolicy.ToUtc(From.Value.Date);requests=requests.Where(r=>r.CreatedUtc>=start);}if(To.HasValue&&To.Value.Year<9999){var end=OperationsPolicy.ToUtc(To.Value.Date.AddDays(1));requests=requests.Where(r=>r.CreatedUtc<end);}
  if(Report=="Invoices"){
   Rows.Add(["Invoice","Supplier","Order","Date / due","Currency","Amount","Status / payment reference"]);
   var q=from i in Db.ProcurementInvoices join o in Db.ProcurementOrders on i.OrderId equals o.Id where requests.Any(r=>r.Id==o.RequestId) select new{i,o.SupplierName,o.Currency};Rows.AddRange((await q.OrderByDescending(x=>x.i.Id).ToListAsync()).Select(x=>new[]{x.i.Number,x.SupplierName,$"PO{x.i.OrderId:000000}",$"{x.i.Date:yyyy-MM-dd} / {x.i.Due:yyyy-MM-dd}",x.Currency,x.i.Amount.ToString("N2"),x.i.Status+" / "+x.i.PaymentReference}));
  }else if(Report=="Supplier spend"){
   Rows.Add(["Supplier","Currency","Orders","Committed order value"]);var q=from o in Db.ProcurementOrders where requests.Any(r=>r.Id==o.RequestId&&r.Status!="Cancelled") group o by new{o.SupplierId,o.SupplierName,o.Currency} into g select new{g.Key.SupplierName,g.Key.Currency,Count=g.Count(),Total=g.Sum(o=>o.Total)};Rows.AddRange((await q.ToListAsync()).Select(x=>new[]{x.SupplierName,x.Currency,x.Count.ToString(),x.Total.ToString("N2")}));
  }else if(Report=="Stock ledger"){
   Rows.Add(["When / EAT","Warehouse","Item","Kind","Quantity","Reference"]);var q=Db.StockMovements.AsNoTracking();if(BranchId.HasValue)q=q.Where(m=>Db.StockWarehouses.Any(w=>w.Id==m.WarehouseId&&w.BranchId==BranchId));if(From.HasValue){var start=OperationsPolicy.ToUtc(From.Value.Date);q=q.Where(m=>m.AtUtc>=start);}if(To.HasValue&&To.Value.Year<9999){var end=OperationsPolicy.ToUtc(To.Value.Date.AddDays(1));q=q.Where(m=>m.AtUtc<end);}if(!string.IsNullOrWhiteSpace(Status))q=q.Where(m=>m.Kind==Status);var warehouses=await Db.StockWarehouses.ToDictionaryAsync(w=>w.Id,w=>w.Name);var items=await Db.StockItems.ToDictionaryAsync(i=>i.Id,i=>i.Name);Rows.AddRange((await q.OrderByDescending(m=>m.Id).ToListAsync()).Select(m=>new[]{OperationsPolicy.Local(m.AtUtc).ToString("yyyy-MM-dd HH:mm"),warehouses.GetValueOrDefault(m.WarehouseId,"Warehouse"),items.GetValueOrDefault(m.StockItemId,"Item"),m.Kind,m.Quantity.ToString("0.####"),m.Reference}));
  }else if(Report=="Outstanding orders"){
   Rows.Add(["Purchase order","Supplier","Item","Ordered","Accepted","Outstanding","Delivery due"]);var orders=await Db.ProcurementOrders.Include(o=>o.Lines).Where(o=>requests.Any(r=>r.Id==o.RequestId&&r.Status!="Cancelled")).ToListAsync();var totals=await Db.ProcurementReceiptLines.GroupBy(l=>l.OrderLineId).Select(g=>new{Id=g.Key,Qty=g.Sum(l=>l.Accepted)}).ToDictionaryAsync(g=>g.Id,g=>g.Qty);foreach(var o in orders)foreach(var l in o.Lines){var qty=totals.GetValueOrDefault(l.Id);if(qty<l.Quantity)Rows.Add([$"PO{o.Id:000000}",o.SupplierName,l.Description,l.Quantity.ToString("0.####"),qty.ToString("0.####"),(l.Quantity-qty).ToString("0.####"),o.DeliveryDue.ToString("yyyy-MM-dd")]);}
  }else if(Report=="Stock"||Report=="Low stock"){
   Rows.Add(["Warehouse","SKU","Item","Unit","On hand","Reorder level"]);var warehouses=Db.StockWarehouses.AsNoTracking();if(BranchId.HasValue)warehouses=warehouses.Where(w=>w.BranchId==BranchId);var stock=await Db.StockMovements.GroupBy(m=>new{m.WarehouseId,m.StockItemId}).Select(g=>new{g.Key.WarehouseId,g.Key.StockItemId,Quantity=g.Sum(m=>m.Quantity)}).ToListAsync();var items=await Db.StockItems.ToListAsync();foreach(var w in await warehouses.ToListAsync())foreach(var i in items){var qty=stock.SingleOrDefault(s=>s.WarehouseId==w.Id&&s.StockItemId==i.Id)?.Quantity??0;if(Report=="Stock"||qty<=i.ReorderLevel)Rows.Add([w.Name,i.Sku,i.Name,i.Unit,qty.ToString("0.####"),i.ReorderLevel.ToString("0.####")]);}
  }else if(Report=="Budgets"){
   Rows.Add(["Branch","Year","Currency","Allocation","Committed","Available"]);var q=Db.ProcurementBudgets.AsNoTracking();if(BranchId.HasValue)q=q.Where(b=>b.BranchId==BranchId);foreach(var b in await q.ToListAsync()){var committed=await Flow.Commitment(b.BranchId,b.Year,b.Currency);Rows.Add([b.BranchId.ToString(),b.Year.ToString(),b.Currency,b.Allocation.ToString("N2"),committed.ToString("N2"),(b.Allocation-committed).ToString("N2")]);}
  }else if(Report=="Deliveries"){
   Rows.Add(["Dispatch","Destination","Expected","Status","Tracking / proof"]);var q=Db.LogisticsDispatches.AsNoTracking();if(BranchId.HasValue)q=q.Where(d=>d.BranchId==BranchId);if(From.HasValue)q=q.Where(d=>d.ExpectedDate>=From.Value.Date);if(To.HasValue)q=q.Where(d=>d.ExpectedDate<=To.Value.Date);if(!string.IsNullOrWhiteSpace(Status))q=q.Where(d=>d.Status==Status);Rows.AddRange((await q.ToListAsync()).Select(d=>new[]{d.Title,d.Destination,d.ExpectedDate.ToString("yyyy-MM-dd"),d.Status,d.TrackingReference+" / "+d.DeliveryProof}));
  }else{
   Rows.Add(["Request","Title","Branch","Currency","Value","Status","Current office","Needed by"]);Rows.AddRange((await requests.OrderByDescending(r=>r.Id).ToListAsync()).Select(r=>new[]{$"PR{r.Id:000000}",r.Title,r.BranchId.ToString(),r.Currency,r.Amount.ToString("N2"),r.Status,ProcurementPolicy.Office(r.Status),r.NeedBy.ToString("yyyy-MM-dd")}));
  }
  if(format!=null)return ExportService.Report(Rows,"procurement-"+Report.ToLowerInvariant().Replace(' ','-'),format);return Page();
 }
}
