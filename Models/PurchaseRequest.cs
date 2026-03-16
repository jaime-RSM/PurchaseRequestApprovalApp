using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequestApprovalApp.Models
{
    public enum PurchaseRequestStatus
    {
        Draft,
        Submitted,
        Approved,
        Rejected,
        Received
    }

    public class PurchaseRequest
    {
        public int Id { get; set; }

        [Required]
        public string RequestNumber { get; set; } = string.Empty;

        [Required]
        public string RequesterName { get; set; } = string.Empty;

        [Required]
        public string VendorName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime RequestDate { get; set; } = DateTime.UtcNow;

        public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Draft;

        public List<PurchaseRequestLine> LineItems { get; set; } = new();

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; } = 0m;
    }
}
