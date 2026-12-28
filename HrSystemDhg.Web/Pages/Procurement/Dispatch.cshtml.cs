using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize(Roles="Admin,Stores,Logistics,Management")]
public class DispatchModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 [BindProperty(SupportsGet=true)] public string? Search{get;set;}
 [BindProperty(SupportsGet=true)] public string? Status{get;set;}
 public List<LogisticsDispatch> Items=[];public List<Branch> Branches=[];public List<FleetVehicle> Vehicles=[];public List<ProcurementRequest> Requests=[];
 public List<StockModel.Person> Drivers=[];
 public async Task OnGetAsync(){await Flow.Gate("logistics.dispatch","Stores","Logistics","Management");Branches=await Db.Branchs.ToListAsync();Vehicles=await Db.FleetVehicles.ToListAsync();Requests=await Db.ProcurementRequests.Where(r=>r.Status=="Ordered"||r.Status=="PartReceived"||r.Status=="Received").OrderByDescending(r=>r.Id).Take(500).ToListAsync();var people=Db.Employees.IgnoreQueryFilters().Where(e=>e.Status=="Active");if(Db.Scoped)people=people.Where(e=>Db.EmployeeAssignments.IgnoreQueryFilters().Any(a=>a.EmployeeId==e.Id&&Db.AllowedBranchIds.Contains(a.BranchId)));Drivers=await people.Select(e=>new StockModel.Person(e.Id,e.FullName+" · "+e.EmployeeNumber)).ToListAsync();var q=Db.LogisticsDispatches.AsNoTracking();if(!string.IsNullOrWhiteSpace(Search))q=q.Where(d=>d.Title.Contains(Search)||d.Destination.Contains(Search)||(d.TrackingReference!=null&&d.TrackingReference.Contains(Search)));if(!string.IsNullOrWhiteSpace(Status))q=q.Where(d=>d.Status==Status);Items=await q.OrderByDescending(d=>d.Id).ToListAsync();}
 public Task<IActionResult> OnPostSaveAsync(int? id,int branchId,int? requestId,int? vehicleId,int? driverId,string title,string destination,string? trackingReference,DateTime expectedDate)=>Save(async()=>{
  await Flow.Gate("logistics.dispatch","Stores","Logistics");if(!await Db.Branchs.AnyAsync(b=>b.Id==branchId)||(Db.Scoped&&!Db.AllowedBranchIds.Contains(branchId)))throw new InvalidOperationException("Select an accessible branch.");if(expectedDate.Year is <2000 or >9998)throw new InvalidOperationException("Select an expected delivery date.");
  if(requestId.HasValue&&!await Db.ProcurementRequests.AnyAsync(r=>r.Id==requestId&&r.BranchId==branchId))throw new InvalidOperationException("Select a request in this branch.");
  if(vehicleId.HasValue&&!await Db.FleetVehicles.AnyAsync(v=>v.Id==vehicleId&&v.BranchId==branchId))throw new InvalidOperationException("Select a vehicle in this branch.");if(vehicleId.HasValue&&await Db.LogisticsDispatches.AnyAsync(d=>d.VehicleId==vehicleId&&d.Status=="Dispatched"&&d.Id!=id))throw new InvalidOperationException("This vehicle already has a dispatch in transit.");
  if(driverId.HasValue&&!await Db.EmployeeAssignments.IgnoreQueryFilters().AnyAsync(a=>a.EmployeeId==driverId&&a.BranchId==branchId&&a.EffectiveFrom<=BusinessClock.Today&&(a.EffectiveTo==null||a.EffectiveTo>=BusinessClock.Today)))throw new InvalidOperationException("Select a driver employed in this branch.");
  var d=id.HasValue?await Db.LogisticsDispatches.SingleOrDefaultAsync(d=>d.Id==id):new LogisticsDispatch();if(d==null)throw new InvalidOperationException("Dispatch not found.");if(d.Status!="Planned")throw new InvalidOperationException("Only planned dispatches can be edited.");d.BranchId=branchId;d.RequestId=requestId;d.VehicleId=vehicleId;d.DriverId=driverId;d.Title=ProcurementService.Text(title,200,"dispatch title");d.Destination=ProcurementService.Text(destination,500,"destination");d.TrackingReference=ProcurementService.Text(trackingReference,100,"tracking reference",false);d.ExpectedDate=expectedDate.Date;if(!id.HasValue)Db.LogisticsDispatches.Add(d);Db.AuditLogs.Add(new(){Actor=Db.ActorId!,Action="Logistics dispatch saved: "+d.Title});
 });
 public Task<IActionResult> OnPostStatusAsync(int id,string action,string? proof)=>Save(async()=>{
  await Flow.Gate("logistics.dispatch","Stores","Logistics");var d=await Db.LogisticsDispatches.SingleOrDefaultAsync(d=>d.Id==id)??throw new InvalidOperationException("Dispatch not found.");
  if(action=="Dispatch"&&d.Status=="Planned"){if(d.VehicleId.HasValue&&await Db.LogisticsDispatches.AnyAsync(x=>x.Id!=id&&x.VehicleId==d.VehicleId&&x.Status=="Dispatched"))throw new InvalidOperationException("This vehicle is already in transit.");d.Status="Dispatched";d.DispatchedUtc=DateTime.UtcNow;}
  else if(action=="Deliver"&&d.Status=="Dispatched"){d.DeliveryProof=ProcurementService.Text(proof,1000,"recipient and delivery proof/reference");d.Status="Delivered";d.DeliveredUtc=DateTime.UtcNow;}
  else if(action=="Cancel"&&d.Status is "Planned" or "Dispatched"){d.DeliveryProof=ProcurementService.Text(proof,1000,"cancellation reason");d.Status="Cancelled";}
  else throw new InvalidOperationException("Invalid dispatch stage.");Db.AuditLogs.Add(new(){Actor=Db.ActorId!,Action=$"Dispatch {id}: {d.Status}. {proof}"});
 });

 const string CsvColumns="BranchId,RequestId,VehicleId,DriverId,Title,Destination,TrackingReference,ExpectedDate";
 public IActionResult OnGetSample()=>RegistrationCsv.Download("dispatch-sample",CsvColumns,[new object?[]{1,null,null,null,"Office delivery","Branch office",null,BusinessClock.Today.AddDays(1)}]);
 public Task<IActionResult> OnPostImportAsync(IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,CsvColumns,row=>OnPostSaveAsync(null,row.Get<int>("BranchId"),row.Get<int?>("RequestId"),row.Get<int?>("VehicleId"),row.Get<int?>("DriverId"),row.Get<string>("Title"),row.Get<string>("Destination"),row.Optional("TrackingReference"),row.Get<DateTime>("ExpectedDate")));
 public async Task<IActionResult> OnGetExportAsync(string format="excel"){await OnGetAsync();return ExportService.Report(new[]{new[]{"Dispatch","Title","Destination","Expected","Status","Tracking","Proof"}}.Concat(Items.Select(d=>new[]{$"DSP{d.Id:000000}",d.Title,d.Destination,d.ExpectedDate.ToString("yyyy-MM-dd"),d.Status,d.TrackingReference??"",d.DeliveryProof??""})),"logistics-deliveries",format);}
}
