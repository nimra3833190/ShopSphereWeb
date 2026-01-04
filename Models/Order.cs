using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopSphereWeb.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        [Required]
        public int CustId { get; set; }

        [ForeignKey("CustId")]
        public DataModel Customer { get; set; }

        [Required]
        [Column(TypeName = "Decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(50)]
        [Column(TypeName = "Varchar(50)")]
        public string Status { get; set; } = "Pending"; // Pending, Processing, Shipped, Delivered, Cancelled

        [StringLength(200)]
        [Column(TypeName = "Varchar(200)")]
        public string ShippingAddress { get; set; }

        [StringLength(50)]
        [Column(TypeName = "Varchar(50)")]
        public string PaymentMethod { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public DateTime? DeliveryDate { get; set; }

        // Navigation property
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}

