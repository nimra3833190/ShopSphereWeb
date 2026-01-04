using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ShopSphereWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace ShopSphereWeb.Controllers
{
    public class HomeController : Controller
    {
        private readonly ShopWebDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ShopWebDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IActionResult Index()
        {
            try
            {
                var products = _context.Products
                    .Where(p => p.IsActive)
                    .OrderByDescending(p => p.CreatedDate)
                    .ToList();

                // Get trending products (products with discount or newest)
                var trendingProducts = products
                    .Where(p => p.DiscountPrice.HasValue)
                    .Take(4)
                    .ToList();

                // Get categories
                var categories = products
                    .GroupBy(p => p.Category)
                    .Select(g => new { Category = g.Key, Count = g.Count() })
                    .ToList();

                ViewBag.TrendingProducts = trendingProducts;
                ViewBag.Categories = categories;
                ViewBag.AllProducts = products;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page data");
                ViewBag.TrendingProducts = new List<Product>();
                ViewBag.Categories = new List<dynamic>();
                ViewBag.AllProducts = new List<Product>();
                return View();
            }
        }

        [HttpPost]
        public IActionResult Search(string searchQuery)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchQuery))
                {
                    return RedirectToAction("Index");
                }

                var products = _context.Products
                    .Where(p => p.IsActive && 
                        (!string.IsNullOrEmpty(p.ProductName) && p.ProductName.Contains(searchQuery)) || 
                        (!string.IsNullOrEmpty(p.Description) && p.Description.Contains(searchQuery)) ||
                        (!string.IsNullOrEmpty(p.Category) && p.Category.Contains(searchQuery)))
                    .ToList();

                return View("SearchResults", products ?? new List<Product>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching products");
                return View("SearchResults", new List<Product>());
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
