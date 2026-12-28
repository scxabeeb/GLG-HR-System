using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Models;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
[Authorize(Roles="Admin,Procurement,Finance")]
public class SuppliersModel(HrDbContext db,ProcurementService workflow):ProcurementPage(db,workflow){
 [BindProperty(SupportsGet=true)]public string? Search{get;set;}
 public List<ProcurementSupplier> Items=[];
 public async Task OnGetAsync(){await Flow.Gate("procurement.suppliers","Procurement","Finance");var q=Db.ProcurementSuppliers.AsNoTracking();if(!string.IsNullOrWhiteSpace(Search))q=q.Where(s=>s.Name.Contains(Search)||s.Code.Contains(Search)||s.Phone.Contains(Search));Items=await q.OrderBy(s=>s.Name).ToListAsync();}
 public Task<IActionResult> OnPostSaveAsync(int? id,string code,string name,string contact,string phone,string? email,string? taxNumber,string? address,string? notes,bool active=true)=>Save(async()=>{
  await Flow.Gate("procurement.suppliers","Procurement");code=ProcurementService.Text(code,40,"supplier code").ToUpperInvariant();if(await Db.ProcurementSuppliers.AnyAsync(s=>s.Code==code&&s.Id!=id))throw new InvalidOperationException("Supplier code already exists.");
  var s=id.HasValue?await Db.ProcurementSuppliers.SingleOrDefaultAsync(s=>s.Id==id):new ProcurementSupplier();if(s==null)throw new InvalidOperationException("Supplier not found.");s.Code=code;s.Name=ProcurementService.Text(name,200,"supplier name");s.Contact=ProcurementService.Text(contact,100,"contact person");s.Phone=ProcurementService.Text(phone,40,"phone number");s.Email=ProcurementService.Text(email,255,"email",false);if(s.Email.Length>0&&!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(s.Email))throw new InvalidOperationException("Enter a valid email.");s.TaxNumber=ProcurementService.Text(taxNumber,100,"tax reference",false);s.Address=ProcurementService.Text(address,500,"address",false);s.Notes=ProcurementService.Text(notes,1000,"notes",false);s.Active=active;if(!id.HasValue)Db.ProcurementSuppliers.Add(s);Db.AuditLogs.Add(new(){Actor=Db.ActorId!,Action=$"Supplier saved: {code} / active={active}"});
 });
 public async Task<IActionResult> OnGetExportAsync(string format="excel"){await Flow.Gate("procurement.suppliers","Procurement","Finance");await OnGetAsync();return ExportService.Report(new[]{new[]{"Code","Name","Contact","Phone","Email","Tax number","Address","Active"}}.Concat(Items.Select(s=>new[]{s.Code,s.Name,s.Contact,s.Phone,s.Email??"",s.TaxNumber??"",s.Address??"",s.Active.ToString()})),"procurement-suppliers",format);}
 public IActionResult OnGetSample()=>RegistrationCsv.Download("supplier-sample","Code,Name,Contact,Phone,Email,TaxNumber,Address",[new object?[]{"SUP001","Supplier name","Contact","+252615000000",null,null,"Garowe"}]);
 public Task<IActionResult> OnPostImportAsync(IFormFile? upload)=>RegistrationCsv.ImportAsync(this,Db,upload,"Code,Name,Contact,Phone,Email,TaxNumber,Address",async row=>{
  await Flow.Gate("procurement.suppliers","Procurement");var code=row.Get<string>("Code");if(await Db.ProcurementSuppliers.AnyAsync(s=>s.Code==code))throw new FormatException("Supplier code already registered.");var result=await OnPostSaveAsync(null,code,row.Get<string>("Name"),row.Get<string>("Contact"),row.Get<string>("Phone"),row.Optional("Email"),row.Optional("TaxNumber"),row.Optional("Address"),null);return result;
 });
}
