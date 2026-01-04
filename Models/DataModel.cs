using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopSphereWeb.Models
{
    public class DataModel
    {
        [Key]
        public int CustId { get; set; }
        [Required]
        [StringLength(25)]
        [Column(TypeName = "Varchar(25)")]
        public string FName { get; set; }
        [Column(TypeName ="Varchar(50)")]
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string LName { get; set; }
        [Required]
        [EmailAddress]
        [Column(TypeName = "Varchar(50)")]

        public string Email { get; set; }
        [Required]
        [StringLength(11)]
        [Column(TypeName = "Varchar(255)")]

        public string Phone { get; set; }
        [Required]
        [StringLength(100)]
        [Column(TypeName = "Varchar(100)")]

        public string password { get; set; }
        [Required]
        [StringLength(100)]
        [Column(TypeName = "Varchar(100)")]

        public string CNPass { get; set; }
        [Column(TypeName = "Varchar(50)")]
        [StringLength(50)]
        public string? Address { get; set; }
     
    }
}
public class Admin
{
    [Key]
    public int AdminID { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; }

    [Required]
    public string FullName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;
}


