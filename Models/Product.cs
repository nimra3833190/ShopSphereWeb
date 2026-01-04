using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopSphereWeb.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }

        [Required]
        [StringLength(100)]
        [Column(TypeName = "Varchar(100)")]
        public string ProductName { get; set; }

        [StringLength(500)]
        [Column(TypeName = "Varchar(500)")]
        [Required]
        public string Description { get; set; }

        [Required]
        [Column(TypeName = "Decimal(18,2)")]
        public decimal Price { get; set; }

        [Column(TypeName = "Decimal(18,2)")]
        public decimal? DiscountPrice { get; set; }

        [Required]
        public int StockQuantity { get; set; }

        [StringLength(50)]
        [Column(TypeName = "Varchar(50)")]
        [Required]
        public string Category { get; set; }

        [StringLength(200)]
        [Column(TypeName = "Varchar(200)")]
        public string ImageUrl { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        [NotMapped]
        public decimal FinalPrice => DiscountPrice.HasValue ? DiscountPrice.Value : Price;
    }
}

