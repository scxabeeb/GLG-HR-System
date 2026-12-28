using System.Security.Claims;
namespace HrSystemDhg.Web.Services;
public static class ProcurementPolicy {
 public static readonly string[] Workers=["Admin","Procurement","Stores","Logistics","Management","Finance","General Secretary","Mayor","Deputy Mayor"];
 public static bool Role(ClaimsPrincipal user,params string[] roles)=>user.IsInRole("Admin")||roles.Any(user.IsInRole);
 public static string Office(string status)=>status switch {
  "Draft" or "Returned"=>"Requester", "DepartmentReview"=>"Management", "Sourcing"=>"Procurement", "FinanceReview"=>"Admin / Finance", "SecretaryReview"=>"General Secretary", "MayorReview"=>"Mayor", "Approved"=>"Procurement — issue order", "Ordered" or "PartReceived"=>"Stores / Logistics — receiving", "Received"=>"Finance — invoices / close", "Closed"=>"Completed", "Cancelled"=>"Closed",_=>status
 };
 public static string InvoiceOffice(string status)=>status switch{"Draft"=>"Finance — match invoice","SecretaryReview"=>"General Secretary","Authorized"=>"Finance — payment","Paid"=>"Completed","Cancelled"=>"Closed",_=>status};
 public static string Menu(string key)=>key switch {"proc-suppliers"=>"procurement.suppliers","proc-stock"=>"logistics.stock","proc-dispatch"=>"logistics.dispatch","proc-reports"=>"procurement.reports","proc-settings"=>"procurement.settings",_=>"procurement.requests"};
 public static string ActionLabel(string name)=>name switch {"OnGetOrderAsync"=>"Download purchase order","OnGetDocumentAsync"=>"View / download document","OnGetExportAsync"=>"Export records","OnGetSample"=>"Download sample CSV","OnPostCreateAsync"=>"Create requisition","OnPostHeaderAsync"=>"Edit requisition details","OnPostDecisionAsync"=>"Review / submit request","OnPostLineAsync"=>"Add / update requested item","OnPostDeleteLineAsync"=>"Remove draft item","OnPostQuoteAsync"=>"Register / update supplier quotation","OnPostPriceAsync"=>"Price quotation item","OnPostAwardAsync"=>"Select preferred supplier","OnPostOrderAsync"=>"Issue purchase order","OnPostReceiveAsync"=>"Receive and inspect goods","OnPostInvoiceAsync"=>"Register / amend invoice","OnPostInvoiceDecisionAsync"=>"Review / authorize / record payment","OnPostMoveAsync"=>"Issue / transfer / adjust stock","OnPostWarehouseAsync"=>"Register / edit warehouse","OnPostItemAsync"=>"Register / edit stock item","OnPostStatusAsync"=>"Update delivery status",_=>System.Text.RegularExpressions.Regex.Replace(name.Replace("Async","").Replace("OnPost","").Replace("OnGet",""),"(?<=[a-z])(?=[A-Z])"," ")};
 public static string[] Decisions(ClaimsPrincipal user,HrSystemDhg.Web.Models.ProcurementRequest r,string? actor,HashSet<string> denied){
  var result=new List<string>();var owner=user.IsInRole("Admin")||r.RequesterId==actor;bool Allow(string key,params string[] roles)=>MenuPermissions.Allows(denied,key)&&Role(user,roles);
  if(owner&&r.Status is "Draft" or "Returned"){result.Add("Submit");result.Add("Cancel");}
  if(owner&&r.Status=="DepartmentReview")result.Add("Cancel");
  if(r.Status=="Sourcing"&&Allow("procurement.sourcing","Procurement")){result.Add("SubmitFinance");result.Add("Return");}
  if(r.RequesterId!=actor||user.IsInRole("Admin")){
   var action=r.Status switch{"DepartmentReview" when Allow("procurement.approve","Management")=>"DepartmentApprove","FinanceReview" when Allow("procurement.finance","Finance")=>"FinanceApprove","SecretaryReview" when Allow("procurement.approve","General Secretary")=>"SecretaryApprove","MayorReview" when Allow("procurement.approve","Mayor")=>"MayorApprove",_=>null};if(action!=null){result.Add(action);result.Add("Return");}
  }
  if(r.Status=="Approved"&&Allow("procurement.orders","Procurement"))result.Add("Reopen");if(r.Status=="Ordered"&&Allow("procurement.orders","Finance"))result.Add("CancelOrder");if(r.Status=="Received"&&Allow("procurement.orders","Procurement"))result.Add("Close");return result.ToArray();
 }
 public static string ActionMenu(string action)=>action switch {
  "OnPostQuoteImportAsync" or "OnGetQuoteSampleAsync" or "OnPostQuoteAsync" or "OnPostPriceAsync" or "OnPostAwardAsync"=>"procurement.sourcing",
  "OnPostOrderAsync"=>"procurement.orders","OnPostReceiveAsync"=>"logistics.receiving",
  "OnPostInvoiceImportAsync" or "OnGetInvoiceSampleAsync" or "OnPostInvoiceAsync" or "OnPostInvoiceDecisionAsync"=>"procurement.invoices",_=>"procurement.requests"
 };
 public static bool NativeAction(ClaimsPrincipal user,string key,string action,HashSet<string> denied){
  if(!key.StartsWith("proc-"))return true;
  if(!MenuPermissions.Allows(denied,Menu(key)))return false;
  if(key=="proc-suppliers"&&action.StartsWith("OnPost"))return Role(user,"Procurement");
  if(key=="proc-stock"&&action.StartsWith("OnPost"))return action=="OnPostMoveAsync"?Role(user,"Stores","Logistics","Management"):Role(user,"Stores","Logistics");
  if(key=="proc-dispatch"&&action.StartsWith("OnPost"))return Role(user,"Stores","Logistics");
  if(key=="proc-settings"&&action.StartsWith("OnPost"))return action=="OnPostPolicyAsync"?user.IsInRole("Admin"):Role(user,"Finance");
  if(key!="proc-details")return true;
  var menu=ActionMenu(action);if(!MenuPermissions.Allows(denied,menu))return false;
  return action switch {
   "OnPostQuoteImportAsync" or "OnGetQuoteSampleAsync" or "OnPostQuoteAsync" or "OnPostPriceAsync" or "OnPostAwardAsync" or "OnPostOrderAsync"=>Role(user,"Procurement"),
   "OnPostReceiveAsync"=>Role(user,"Stores","Logistics"),
   "OnPostInvoiceImportAsync" or "OnGetInvoiceSampleAsync" or "OnPostInvoiceAsync"=>Role(user,"Procurement","Finance"),
   "OnPostInvoiceDecisionAsync"=>Role(user,"Finance","General Secretary"),_=>true
  };
 }
}
