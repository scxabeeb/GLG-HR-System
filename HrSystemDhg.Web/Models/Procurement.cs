using System.ComponentModel.DataAnnotations;
namespace HrSystemDhg.Web.Models;
public class ProcurementSettings {
 public int Id {get;set;}=1;
 public int MinimumQuotes {get;set;}=3;
 public decimal MayorThreshold {get;set;}=0;
 public bool RequireBudget {get;set;}=true;
}
public class ProcurementBudget {
 public int Id {get;set;} public int BranchId {get;set;} public int Year {get;set;}
 [MaxLength(3)] public string Currency {get;set;}="USD";
 public decimal Allocation {get;set;}
 [MaxLength(160)] public string Reference {get;set;}="";
}
public class ProcurementSupplier {
 public int Id {get;set;}
 [MaxLength(40)] public string Code {get;set;}="";
 [MaxLength(200)] public string Name {get;set;}="";
 [MaxLength(100)] public string Contact {get;set;}="";
 [MaxLength(40)] public string Phone {get;set;}="";
 [MaxLength(255)] public string? Email {get;set;}
 [MaxLength(100)] public string? TaxNumber {get;set;}
 [MaxLength(500)] public string? Address {get;set;}
 [MaxLength(1000)] public string? Notes {get;set;}
 public bool Active {get;set;}=true;
}
public class ProcurementRequest {
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string Number=>$"PR{Id:000000}";
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string CurrentOffice=>HrSystemDhg.Web.Services.ProcurementPolicy.Office(Status);
 public int Id {get;set;} public int BranchId {get;set;} public int? DepartmentId {get;set;}
 [MaxLength(255)] public string RequesterId {get;set;}="";
 [MaxLength(200)] public string Title {get;set;}="";
 [MaxLength(2500)] public string Justification {get;set;}="";
 [MaxLength(100)] public string BudgetCode {get;set;}="";
 [MaxLength(3)] public string Currency {get;set;}="USD";
 [MaxLength(30)] public string Priority {get;set;}="Normal";
 [MaxLength(40)] public string Status {get;set;}="Draft";
 public DateTime NeedBy {get;set;}
 public DateTime CreatedUtc {get;set;}=DateTime.UtcNow;
 public DateTime UpdatedUtc {get;set;}=DateTime.UtcNow;
 public int FiscalYear {get;set;}
 public decimal Amount {get;set;}
 public int? SelectedQuoteId {get;set;}
 [MaxLength(1000)] public string? AwardReason {get;set;}
 [MaxLength(1000)] public string? QuoteWaiverReason {get;set;}
 public List<ProcurementLine> Lines {get;set;}=[];
}
public class ProcurementLine {
 public int Id {get;set;} public int RequestId {get;set;} public int? StockItemId {get;set;}
 [MaxLength(500)] public string Description {get;set;}="";
 [MaxLength(30)] public string Unit {get;set;}="each";
 public decimal Quantity {get;set;} public decimal EstimatedUnitPrice {get;set;}
}
public class ProcurementQuote {
 public int Id {get;set;} public int RequestId {get;set;} public int SupplierId {get;set;}
 [MaxLength(100)] public string Reference {get;set;}="";
 public DateTime ValidUntil {get;set;}
 public int DeliveryDays {get;set;}
 public decimal Freight {get;set;}
 [MaxLength(1000)] public string? Terms {get;set;}
 public List<ProcurementQuoteLine> Lines {get;set;}=[];
}
public class ProcurementQuoteLine {
 public int Id {get;set;} public int QuoteId {get;set;} public int RequestLineId {get;set;}
 public decimal UnitPrice {get;set;} public decimal TaxPercent {get;set;}
}
public class ProcurementOrder {
 public int Id {get;set;} public int RequestId {get;set;} public int SupplierId {get;set;}
 [MaxLength(200)] public string SupplierName {get;set;}="";
 [MaxLength(255)] public string IssuedBy {get;set;}="";
 public DateTime IssuedUtc {get;set;}=DateTime.UtcNow;
 public DateTime DeliveryDue {get;set;}
 [MaxLength(3)] public string Currency {get;set;}="USD";
 public decimal Total {get;set;} public decimal Freight {get;set;}
 public List<ProcurementOrderLine> Lines {get;set;}=[];
}
public class ProcurementOrderLine {
 public int Id {get;set;} public int OrderId {get;set;} public int RequestLineId {get;set;}
 public int? StockItemId {get;set;}
 [MaxLength(500)] public string Description {get;set;}="";
 [MaxLength(30)] public string Unit {get;set;}="each";
 public decimal Quantity {get;set;} public decimal UnitPrice {get;set;} public decimal TaxPercent {get;set;}
}
public class ProcurementReceipt {
 public int Id {get;set;} public int OrderId {get;set;} public Guid Token {get;set;}
 public int WarehouseId {get;set;} public DateTime ReceivedDate {get;set;}
 [MaxLength(100)] public string DeliveryNote {get;set;}="";
 [MaxLength(255)] public string ReceiverId {get;set;}="";
 [MaxLength(1000)] public string? Notes {get;set;}
 public List<ProcurementReceiptLine> Lines {get;set;}=[];
}
public class ProcurementReceiptLine {
 public int Id {get;set;} public int ReceiptId {get;set;} public int OrderLineId {get;set;}
 public decimal Accepted {get;set;} public decimal Rejected {get;set;}
}
public class ProcurementInvoice {
 [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string CurrentOffice=>HrSystemDhg.Web.Services.ProcurementPolicy.InvoiceOffice(Status);
 public int Id {get;set;} public int OrderId {get;set;} public int SupplierId {get;set;}
 [MaxLength(100)] public string Number {get;set;}="";
 public DateTime Date {get;set;} public DateTime Due {get;set;} public decimal Amount {get;set;}
 [MaxLength(30)] public string Status {get;set;}="Draft";
 [MaxLength(100)] public string? PaymentReference {get;set;}
 public DateTime? PaidDate {get;set;}
}
public class ProcurementEvent {
 public int Id {get;set;} public int RequestId {get;set;}
 public DateTime AtUtc {get;set;}=DateTime.UtcNow;
 [MaxLength(255)] public string ActorId {get;set;}="";
 [MaxLength(100)] public string Action {get;set;}="";
 [MaxLength(40)] public string Status {get;set;}="";
 [MaxLength(2000)] public string Note {get;set;}="";
}
public class ProcurementDocument {
 public int Id {get;set;} public int RequestId {get;set;}
 [MaxLength(255)] public string Name {get;set;}="";
 [MaxLength(100)] public string ContentType {get;set;}="";
 [MaxLength(50)] public string Category {get;set;}="Supporting document";
 [MaxLength(255)] public string UploadedBy {get;set;}="";
 public DateTime UploadedUtc {get;set;}=DateTime.UtcNow;
 public byte[] Content {get;set;}=[];
}
public class StockItem {
 public int Id {get;set;}
 [MaxLength(40)] public string Sku {get;set;}="";
 [MaxLength(200)] public string Name {get;set;}="";
 [MaxLength(30)] public string Unit {get;set;}="each";
 [MaxLength(100)] public string Category {get;set;}="General";
 public decimal ReorderLevel {get;set;}
 public bool Active {get;set;}=true;
}
public class StockWarehouse {
 public int Id {get;set;} public int BranchId {get;set;}
 [MaxLength(40)] public string Code {get;set;}="";
 [MaxLength(200)] public string Name {get;set;}="";
 [MaxLength(500)] public string? Location {get;set;}
 public bool Active {get;set;}=true;
}
public class StockMovement {
 public int Id {get;set;} public Guid Batch {get;set;} public int WarehouseId {get;set;} public int StockItemId {get;set;}
 public int? ReceiptId {get;set;} public int? EmployeeId {get;set;} public int? DepartmentId {get;set;}
 [MaxLength(30)] public string Kind {get;set;}="Receipt";
 public decimal Quantity {get;set;} public decimal UnitCost {get;set;}
 public DateTime AtUtc {get;set;}=DateTime.UtcNow;
 [MaxLength(255)] public string ActorId {get;set;}="";
 [MaxLength(500)] public string Reference {get;set;}="";
}
public class LogisticsDispatch {
 public int Id {get;set;} public int BranchId {get;set;} public int? RequestId {get;set;}
 public int? VehicleId {get;set;} public int? DriverId {get;set;}
 [MaxLength(200)] public string Title {get;set;}="";
 [MaxLength(500)] public string Destination {get;set;}="";
 [MaxLength(100)] public string? TrackingReference {get;set;}
 [MaxLength(40)] public string Status {get;set;}="Planned";
 public DateTime ExpectedDate {get;set;} public DateTime? DispatchedUtc {get;set;} public DateTime? DeliveredUtc {get;set;}
 [MaxLength(1000)] public string? DeliveryProof {get;set;}
}
