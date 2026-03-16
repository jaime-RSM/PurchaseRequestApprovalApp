using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PurchaseRequestApprovalApp.Models
{
    public class PurchaseRequestLine
    {
        public int Id { get; set; }

        public int PurchaseRequestId { get; set; }

        [Required]
        public string ItemName { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public int Quantity { get; set; }

        [Range(0.0, double.MaxValue, ErrorMessage = "Unit price must be 0 or greater")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [NotMapped]
        [Column(TypeName = "decimal(18,2)")]
        public decimal LineTotal => Quantity * UnitPrice;

        public PurchaseRequest? PurchaseRequest { get; set; }
    }
}
