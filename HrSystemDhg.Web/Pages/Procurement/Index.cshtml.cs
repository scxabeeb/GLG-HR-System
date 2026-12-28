using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize]
public class IndexModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 [BindProperty(SupportsGet=true)] public string? Search {get;set;}
 [BindProperty(SupportsGet=true)] public string? Status {get;set;}
 [BindProperty(SupportsGet=true)] public int? BranchId {get;set;}
 public List<ProcurementRequest> Items=[];public List<Branch> Branches=[];public List<Department> Departments=[];
 public int Pending;public int OpenOrders;public int Total;
 public async Task OnGetAsync(){await Flow.Gate("procurement.requests");Branches=await Db.Branchs.OrderBy(b=>b.Name).ToListAsync();Departments=await Db.Departments.OrderBy(d=>d.Name).ToListAsync();var q=Db.ProcurementRequests.AsNoTracking();Total=await q.CountAsync();Pending=await q.CountAsync(r=>new[]{"DepartmentReview","FinanceReview","SecretaryReview","MayorReview"}.Contains(r.Status));OpenOrders=await q.CountAsync(r=>r.Status=="Ordered"||r.Status=="PartReceived");if(!string.IsNullOrWhiteSpace(Search)){Search=Search.Trim();q=q.Where(r=>r.Title.Contains(Search)||r.BudgetCode.Contains(Search));}if(!string.IsNullOrWhiteSpace(Status))q=q.Where(r=>r.Status==Status);if(BranchId.HasValue)q=q.Where(r=>r.BranchId==BranchId);Items=await q.OrderByDescending(r=>r.Id).ToListAsync();}
 public async Task<IActionResult> OnPostCreateAsync(int branchId,int? departmentId,string title,string justification,string currency,string budgetCode,DateTime needBy,string priority){int id=0;var result=await Save(async()=>{id=await Flow.Create(branchId,departmentId,title,justification,currency,budgetCode,needBy,priority);});return result is RedirectToPageResult&&!TempData.ContainsKey("ProcError")?RedirectToPage("./Details",new{id}):result;}

 const string CsvColumns="BranchId,DepartmentId,Title,Justification,Currency,BudgetCode,NeedBy,Priority,ItemDescription,Unit,Quantity,EstimatedUnitPrice";
 public IActionResult OnGetSample()=>RegistrationCsv.Download("requisition-sample",CsvColumns,[new object?[]{1,null,"Office supplies","Office operations","USD","OFFICE",BusinessClock.Today.AddDays(14),"Normal","Printer paper","box",10,5}]);
 public Task<IActionResult> OnPostImportAsync(IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,CsvColumns,row=>Save(async()=>{var id=await Flow.Create(row.Get<int>("BranchId"),row.Get<int?>("DepartmentId"),row.Get<string>("Title"),row.Get<string>("Justification"),row.Get<string>("Currency"),row.Get<string>("BudgetCode"),row.Get<DateTime>("NeedBy"),row.Get<string>("Priority"));await Flow.AddLine(id,null,row.Get<string>("ItemDescription"),row.Get<string>("Unit"),row.Get<decimal>("Quantity"),row.Get<decimal>("EstimatedUnitPrice"));}));
 public async Task<IActionResult> OnGetExportAsync(string format="excel"){await OnGetAsync();return ExportService.Report(new[]{new[]{"Request","Title","Branch","Currency","Amount","Status","Current office","Need by"}}.Concat(Items.Select(r=>new[]{$"PR{r.Id:000000}",r.Title,r.BranchId.ToString(),r.Currency,r.Amount.ToString("N2"),r.Status,ProcurementPolicy.Office(r.Status),r.NeedBy.ToString("yyyy-MM-dd")})),"purchase-requisitions",format);}
}
