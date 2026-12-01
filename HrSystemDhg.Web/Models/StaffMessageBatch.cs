using System.ComponentModel.DataAnnotations;
namespace HrSystemDhg.Web.Models;
public class StaffMessageBatch
{
    public Guid Id { get; set; }
    [MaxLength(255)] public string SenderId { get; set; } = "";
    [MaxLength(160)] public string Message { get; set; } = "";
    [MaxLength(20)] public string Audience { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
    public int RecipientCount { get; set; }
    public int WhatsAppCount { get; set; }
}
