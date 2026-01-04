using System.Collections.Generic;

namespace ShopSphereWeb.Models
{
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public List<Order> RecentOrders { get; set; }
        public List<Product> TopProducts { get; set; }
        public List<DataModel> NewCustomers { get; set; }
    }
}
