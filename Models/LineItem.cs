using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace PurchaseRequestApprovalApp.Models
{
    public class LineItem
    {
        public int Id { get; set; }

        public int PurchaseRequestId { get; set; }

        [Required]
        public string Description { get; set; } = string.Empty;

        [Range(0.0, double.MaxValue)]
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [NotMapped]
        public decimal LineTotal => Quantity * UnitPrice;

        public PurchaseRequest? PurchaseRequest { get; set; }
    }
}
