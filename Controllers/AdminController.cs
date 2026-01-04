using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopSphereWeb.Models;

namespace ShopSphereWeb.Controllers
{
    public class AdminController : Controller
    {
        private readonly ShopWebDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ShopWebDbContext context, ILogger<AdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private bool IsAdmin()
        {
            var email = HttpContext.Session.GetString("UserEmail") ?? string.Empty;
            return email.Equals("admin@shopsphere.com", StringComparison.OrdinalIgnoreCase);
        }

        [HttpGet]
        public IActionResult Dashboard()
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            try
            {
                var totalCustomers = _context.Customer.Count();
                var totalProducts = _context.Products.Count();
                var totalOrders = _context.Orders.Count();
                var revenue = _context.Orders.Sum(o => o.TotalAmount);
                var recentOrders = _context.Orders
                    .Include(o => o.Customer)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(12)
                    .ToList();

                ViewBag.TotalCustomers = totalCustomers;
                ViewBag.TotalProducts = totalProducts;
                ViewBag.TotalOrders = totalOrders;
                ViewBag.Revenue = revenue;
                ViewBag.RecentOrders = recentOrders;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                ViewBag.TotalCustomers = 0;
                ViewBag.TotalProducts = 0;
                ViewBag.TotalOrders = 0;
                ViewBag.Revenue = 0m;
                ViewBag.RecentOrders = new List<Order>();
                return View();
            }
        }
    }
}
