using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize(Roles="Admin,Finance")]
public class SettingsModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 public ProcurementSettings Policy=new();public List<ProcurementBudget> Budgets=[];public List<Branch> Branches=[];
 public async Task OnGetAsync(){await Flow.Gate("procurement.settings","Finance");Policy=await Flow.Settings();Budgets=await Db.ProcurementBudgets.OrderByDescending(b=>b.Year).ToListAsync();Branches=await Db.Branchs.ToListAsync();}
 public Task<IActionResult> OnPostPolicyAsync(int minimumQuotes,decimal mayorThreshold,bool requireBudget)=>Save(async()=>{
  await Flow.Gate("procurement.settings");if(!User.IsInRole("Admin"))throw new UnauthorizedAccessException();if(minimumQuotes<1||minimumQuotes>10||mayorThreshold<0||mayorThreshold>100000000)throw new InvalidOperationException("Use 1–10 quotations and a valid Mayor threshold.");var s=await Db.ProcurementSettings.SingleOrDefaultAsync(s=>s.Id==1);if(s==null){s=new();Db.ProcurementSettings.Add(s);}s.MinimumQuotes=minimumQuotes;s.MayorThreshold=mayorThreshold;s.RequireBudget=requireBudget;Db.AuditLogs.Add(new(){Actor=Db.ActorId!,Action=$"Procurement policy updated: quotations {minimumQuotes}, Mayor threshold {mayorThreshold}, budget required {requireBudget}"});
 });
 public Task<IActionResult> OnPostBudgetAsync(int branchId,int year,string currency,decimal allocation,string reference)=>Save(async()=>{
  await Flow.Gate("procurement.settings","Finance");if(year is <2000 or >9998||allocation<0||allocation>100000000)throw new InvalidOperationException("Enter a valid fiscal year and allocation.");if(!await Db.Branchs.AnyAsync(b=>b.Id==branchId)||(Db.Scoped&&!Db.AllowedBranchIds.Contains(branchId)))throw new InvalidOperationException("Select an accessible branch.");currency=ProcurementService.Currency(currency);if(await Flow.Commitment(branchId,year,currency)>allocation)throw new InvalidOperationException("Allocation cannot be reduced below committed procurement value.");var b=await Db.ProcurementBudgets.SingleOrDefaultAsync(b=>b.BranchId==branchId&&b.Year==year&&b.Currency==currency);if(b==null){b=new(){BranchId=branchId,Year=year,Currency=currency};Db.ProcurementBudgets.Add(b);}b.Allocation=ProcurementService.Money(allocation);b.Reference=ProcurementService.Text(reference,160,"budget authorization reference");Db.AuditLogs.Add(new(){Actor=Db.ActorId!,Action=$"Budget allocation updated: branch {branchId}, {year}, {currency} {allocation}. {reference}"});
 });

 public IActionResult OnGetSample()=>RegistrationCsv.Download("procurement-budget-sample","BranchId,Year,Currency,Allocation,Reference",[new object?[]{1,BusinessClock.Today.Year,"USD",10000,"Council budget authorization"}]);
 public Task<IActionResult> OnPostImportAsync(IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,"BranchId,Year,Currency,Allocation,Reference",row=>OnPostBudgetAsync(row.Get<int>("BranchId"),row.Get<int>("Year"),row.Get<string>("Currency"),row.Get<decimal>("Allocation"),row.Get<string>("Reference")));
 public async Task<IActionResult> OnGetExportAsync(string format="excel"){await OnGetAsync();return ExportService.Report(new[]{new[]{"BranchId","Year","Currency","Allocation","Reference"}}.Concat(Budgets.Select(b=>new[]{b.BranchId.ToString(),b.Year.ToString(),b.Currency,b.Allocation.ToString("N2"),b.Reference})),"procurement-budgets",format);}
}
