using System.Security.Claims;
namespace HrSystemDhg.Web.Services;
public static class PayrollWorkflow
{
    public static bool Generate(ClaimsPrincipal user)=>user.IsInRole("HR")||user.IsInRole("Admin");
    public static bool Review(ClaimsPrincipal user)=>user.IsInRole("Finance")||user.IsInRole("Admin");
    public static bool Approve(ClaimsPrincipal user)=>user.IsInRole("General Secretary");
    public static bool FinalApprove(ClaimsPrincipal user,bool delegated)=>user.IsInRole("Mayor")||(user.IsInRole("Deputy Mayor")&&delegated);
    public static bool CanDecide(ClaimsPrincipal user,string status,string action,bool delegated=false)=>action switch {
        "Submit"=>Review(user)&&status is ("Calculated" or "Reviewed"),
        "Approve"=>status=="Submitted"?Approve(user):status=="SecretaryApproved"&&FinalApprove(user,delegated),
        "Reject"=>status=="SecretaryApproved"?FinalApprove(user,delegated):status=="Submitted"?Approve(user):status is ("Calculated" or "Reviewed")&&Review(user),
        "Reopen"=>Generate(user)&&status is ("Calculated" or "Reviewed" or "Submitted" or "SecretaryApproved" or "Locked"),
        "Paid"=>Review(user)&&status is ("Locked" or "Paid"),_=>false
    };
    public static string Label(string status)=>status switch {
        "Draft"=>"HR preparation", "Calculated"=>"Awaiting Finance / Admin review", "Reviewed"=>"Reviewed — ready to submit",
        "Submitted"=>"Awaiting General Secretary approval", "SecretaryApproved"=>"Awaiting Mayor approval", "Locked"=>"Approved", "Paid"=>"Paid",_=>status
    };
    public static string Office(string status)=>status switch {
        "Draft"=>"HR", "Calculated" or "Reviewed"=>"Admin / Finance", "Submitted"=>"General Secretary",
        "SecretaryApproved"=>"Mayor / authorized Deputy Mayor", "Locked"=>"Admin / Finance — payment", "Paid"=>"Completed",_=>"Not assigned"
    };
    public static int Stage(string status)=>status switch {"Calculated" or "Reviewed"=>1,"Submitted"=>2,"SecretaryApproved"=>3,"Locked"=>4,"Paid"=>5,_=>0};
}
