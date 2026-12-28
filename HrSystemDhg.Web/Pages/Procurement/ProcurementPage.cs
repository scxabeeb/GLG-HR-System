using HrSystemDhg.Web.Data;
using HrSystemDhg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace HrSystemDhg.Web.Pages.Procurement;
public abstract class ProcurementPage(HrDbContext db,ProcurementService workflow):PageModel {
 protected HrDbContext Db=>db;protected ProcurementService Flow=>workflow;
 protected async Task<IActionResult> Save(Func<Task> action,string? page=null,object? route=null){
  if(!ModelState.IsValid)return BadRequest(string.Join(" ",ModelState.Values.SelectMany(v=>v.Errors).Select(e=>e.ErrorMessage)));
  try{await workflow.Write(action);TempData["Success"]="Saved successfully.";return RedirectToPage(page,route);}
  catch(UnauthorizedAccessException){db.ChangeTracker.Clear();return Forbid();}
  catch(InvalidOperationException e){db.ChangeTracker.Clear();if(Request.Path.StartsWithSegments("/api"))return BadRequest(e.Message);ModelState.AddModelError("",e.Message);TempData["ProcError"]=e.Message;return RedirectToPage(page,route);}
  catch(DbUpdateException){db.ChangeTracker.Clear();return BadRequest("This reference already exists or the record changed. Refresh and check the details.");}
  catch(MySqlConnector.MySqlException){db.ChangeTracker.Clear();return BadRequest("Another officer is updating this record. Refresh and retry.");}
 }
}
