using System.ComponentModel.DataAnnotations;
namespace HrSystemDhg.Web.Models;
public class PayrollApprovalDelegation
{
    [MaxLength(255)] public string DeputyId {get;set;}="";
    [MaxLength(255)] public string MayorId {get;set;}="";
    public bool Active {get;set;}
    public DateTime ChangedUtc {get;set;}
}
