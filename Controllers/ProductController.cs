using Microsoft.AspNetCore.Mvc;
using ShopSphereWeb.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using System.IO;

namespace ShopSphereWeb.Controllers
{
    public class ProductController : Controller
    {
        private readonly ShopWebDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ProductController> _logger;

        public ProductController(ShopWebDbContext context, ILogger<ProductController> logger, IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }

        private bool IsAdmin()
        {
            var email = HttpContext.Session.GetString("UserEmail") ?? string.Empty;
            return email.Equals("admin@shopsphere.com", StringComparison.OrdinalIgnoreCase);
        }

        public IActionResult Index(string? category = null)
        {
            try
            {
                var query = _context.Products.Where(p => p.IsActive);

                if (!string.IsNullOrEmpty(category))
                {
                    query = query.Where(p => p.Category == category);
                }

                var products = query.OrderByDescending(p => p.CreatedDate).ToList();
                
                ViewBag.SelectedCategory = category;
                return View(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading products: {Message}", ex.Message);
                ViewBag.SelectedCategory = category;
                return View(new List<Product>());
            }
        }

        public IActionResult Details(int id)
        {
            try
            {
                var product = _context.Products.FirstOrDefault(p => p.ProductId == id && p.IsActive);
                
                if (product == null)
                {
                    return NotFound();
                }

                // Get related products (same category, exclude current)
                var relatedProducts = _context.Products
                    .Where(p => !string.IsNullOrEmpty(p.Category) && 
                                p.Category == product.Category && 
                                p.ProductId != id && 
                                p.IsActive)
                    .Take(4)
                    .ToList();

                ViewBag.RelatedProducts = relatedProducts ?? new List<Product>();
                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading product details: {Message}", ex.Message);
                return NotFound();
            }
        }

        [HttpGet]
        public IActionResult AddProduct()
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }

            ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
            ViewBag.IsEdit = false;
            return View(new Product { IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(Product model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }

            try
            {
                var discountRaw = Request.Form["DiscountPrice"].ToString();
                if (string.IsNullOrWhiteSpace(discountRaw))
                {
                    model.DiscountPrice = null;
                    ModelState.Remove(nameof(model.DiscountPrice));
                }
                var stockRaw = Request.Form["StockQuantity"].ToString();
                if (string.IsNullOrWhiteSpace(stockRaw))
                {
                    model.StockQuantity = 0;
                    ModelState.Remove(nameof(model.StockQuantity));
                }

                if (string.IsNullOrWhiteSpace(model.ProductName)) { ModelState.AddModelError("ProductName", "Product name is required"); }
                if (string.IsNullOrWhiteSpace(model.Category)) { ModelState.AddModelError("Category", "Category is required"); }
                if (model.Price <= 0) { ModelState.AddModelError("Price", "Price must be greater than 0"); }
                if (model.StockQuantity < 0) { ModelState.AddModelError("StockQuantity", "Stock cannot be negative"); }
                if (model.DiscountPrice.HasValue && model.DiscountPrice.Value < 0) { ModelState.AddModelError("DiscountPrice", "Discount must be positive"); }
                if (model.DiscountPrice.HasValue && model.DiscountPrice.Value >= model.Price) { ModelState.AddModelError("DiscountPrice", "Discount must be less than price"); }
                if (string.IsNullOrWhiteSpace(model.Description)) { ModelState.AddModelError("Description", "Description is required"); }
                // Image optional – use placeholder if not uploaded
                if (!ModelState.IsValid)
                {
                    ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
                    ViewBag.IsEdit = false;
                    TempData["ErrorMessage"] = "Please correct the highlighted errors and try again.";
                    return View(model);
                }

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var imagesDir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "Images");
                    if (!Directory.Exists(imagesDir)) { Directory.CreateDirectory(imagesDir); }

                    var ext = Path.GetExtension(ImageFile.FileName);
                    var fileName = $"product_{Guid.NewGuid():N}{ext}";
                    var savePath = Path.Combine(imagesDir, fileName);
                    using var stream = new FileStream(savePath, FileMode.Create);
                    await ImageFile.CopyToAsync(stream);
                    model.ImageUrl = $"/Images/{fileName}";
                }
                else
                {
                    model.ImageUrl = "https://via.placeholder.com/500x500?text=No+Image";
                }

                if (model.DiscountPrice.HasValue)
                {
                    var final = model.Price - model.DiscountPrice.Value;
                    if (final < 0) { final = 0; }
                    model.DiscountPrice = final;
                }
                else
                {
                    model.DiscountPrice = null;
                }

                model.CreatedDate = DateTime.Now;
                _context.Products.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Product added successfully!";
                return RedirectToAction("AdminList");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding product");
                ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
                ViewBag.IsEdit = false;
                ViewBag.Error = "An error occurred while saving the product.";
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult ProductAddedSuccess(int id)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            var product = _context.Products.FirstOrDefault(p => p.ProductId == id);
            if (product == null) { return RedirectToAction("AdminList"); }
            return View(product);
        }

        [HttpGet]
        public IActionResult AdminList()
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            var products = _context.Products.OrderByDescending(p => p.CreatedDate).ToList();
            return View(products);
        }

        [HttpGet]
        public IActionResult EditProduct(int id)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            var product = _context.Products.FirstOrDefault(p => p.ProductId == id);
            if (product == null) { return NotFound(); }
            ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
            ViewBag.IsEdit = true;
            return View("AddProduct", product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(Product model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }

            try
            {
                var discountRaw = Request.Form["DiscountPrice"].ToString();
                if (string.IsNullOrWhiteSpace(discountRaw))
                {
                    model.DiscountPrice = null;
                    ModelState.Remove(nameof(model.DiscountPrice));
                }
                var stockRaw = Request.Form["StockQuantity"].ToString();
                if (string.IsNullOrWhiteSpace(stockRaw))
                {
                    model.StockQuantity = 0;
                    ModelState.Remove(nameof(model.StockQuantity));
                }

                var existing = _context.Products.FirstOrDefault(p => p.ProductId == model.ProductId);
                if (existing == null) { return NotFound(); }

                if (string.IsNullOrWhiteSpace(model.ProductName)) { ModelState.AddModelError("ProductName", "Product name is required"); }
                if (string.IsNullOrWhiteSpace(model.Category)) { ModelState.AddModelError("Category", "Category is required"); }
                if (model.Price <= 0) { ModelState.AddModelError("Price", "Price must be greater than 0"); }
                if (model.StockQuantity < 0) { ModelState.AddModelError("StockQuantity", "Stock cannot be negative"); }
                if (model.DiscountPrice.HasValue && model.DiscountPrice.Value < 0) { ModelState.AddModelError("DiscountPrice", "Discount must be positive"); }
                if (model.DiscountPrice.HasValue && model.DiscountPrice.Value >= model.Price) { ModelState.AddModelError("DiscountPrice", "Discount must be less than price"); }

                if (!ModelState.IsValid)
                {
                    ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
                    ViewBag.IsEdit = true;
                    return View("AddProduct", model);
                }

                existing.ProductName = model.ProductName;
                existing.Category = model.Category;
                existing.Price = model.Price;
                existing.Description = model.Description;
                existing.StockQuantity = model.StockQuantity;
                existing.IsActive = model.IsActive;

                if (model.DiscountPrice.HasValue)
                {
                    var final = model.Price - model.DiscountPrice.Value;
                    if (final < 0) { final = 0; }
                    existing.DiscountPrice = final;
                }
                else
                {
                    existing.DiscountPrice = null;
                }

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var imagesDir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "Images");
                    if (!Directory.Exists(imagesDir)) { Directory.CreateDirectory(imagesDir); }

                    var ext = Path.GetExtension(ImageFile.FileName);
                    var fileName = $"product_{Guid.NewGuid():N}{ext}";
                    var savePath = Path.Combine(imagesDir, fileName);
                    using var stream = new FileStream(savePath, FileMode.Create);
                    await ImageFile.CopyToAsync(stream);
                    existing.ImageUrl = $"/Images/{fileName}";
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Product updated successfully!";
                return RedirectToAction("AdminList");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product");
                ViewBag.Error = "An error occurred while updating the product.";
                ViewBag.Categories = new List<string> { "Electronics", "Fashion", "Accessories", "Home", "Fitness", "Other" };
                ViewBag.IsEdit = true;
                return View("AddProduct", model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteProduct(int id)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            try
            {
                var product = _context.Products.FirstOrDefault(p => p.ProductId == id);
                if (product == null) { return NotFound(); }
                _context.Products.Remove(product);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Product deleted successfully!";
                return RedirectToAction("AdminList");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product");
                TempData["ErrorMessage"] = "Unable to delete product.";
                return RedirectToAction("AdminList");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int id, bool isActive)
        {
            if (!IsAdmin()) { return RedirectToAction("Login", "Account"); }
            try
            {
                var product = _context.Products.FirstOrDefault(p => p.ProductId == id);
                if (product == null) { return NotFound(); }
                product.IsActive = isActive;
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Product status updated.";
                return RedirectToAction("AdminList");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product status");
                TempData["ErrorMessage"] = "Unable to update status.";
                return RedirectToAction("AdminList");
            }
        }
    }
}
