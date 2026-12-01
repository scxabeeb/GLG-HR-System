using System.Text.RegularExpressions;
namespace HrSystemDhg.Web.Services;
public static class EmployeeContact
{
    public static string? Email(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    public static string? Phone(string? value){
        var digits=Regex.Replace(value??"",@"[\s()-]","");
        if(Regex.IsMatch(digits,@"\A[0-9]{9}\z"))digits="+252"+digits;
        return Regex.IsMatch(digits,@"\A\+252[0-9]{9}\z")?digits:null;
    }
}
