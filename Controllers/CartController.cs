using Microsoft.AspNetCore.Mvc;
using ShopSphereWeb.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ShopSphereWeb.Controllers
{
    public class CartController : Controller
    {
        private readonly ShopWebDbContext _context;
        private readonly ILogger<CartController> _logger;

        public CartController(ShopWebDbContext context, ILogger<CartController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IActionResult Index()
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                var customerId = int.Parse(userId);
                var cartItems = _context.Carts
                    .Include(c => c.Product)
                    .Where(c => c.CustId == customerId && c.Product != null && c.Product.IsActive)
                    .ToList();

                return View(cartItems);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading cart");
                return View(new List<Cart>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int productId)
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Please login to add items to cart" });
                }

                var customerId = int.Parse(userId);
                var product = _context.Products.FirstOrDefault(p => p.ProductId == productId && p.IsActive);

                if (product == null || product.StockQuantity <= 0)
                {
                    return Json(new { success = false, message = "Product not available" });
                }

                var existingCartItem = _context.Carts
                    .FirstOrDefault(c => c.CustId == customerId && c.ProductId == productId);

                if (existingCartItem != null)
                {
                    if (existingCartItem.Quantity < product.StockQuantity)
                    {
                        existingCartItem.Quantity++;
                    }
                    else
                    {
                        return Json(new { success = false, message = "Maximum stock reached" });
                    }
                }
                else
                {
                    var cartItem = new Cart
                    {
                        CustId = customerId,
                        ProductId = productId,
                        Quantity = 1,
                        AddedDate = DateTime.Now
                    };
                    _context.Carts.Add(cartItem);
                }

                _context.SaveChanges();

                var cartCount = _context.Carts
                    .Where(c => c.CustId == customerId)
                    .Sum(c => c.Quantity);
                HttpContext.Session.SetInt32("CartCount", cartCount);

                return Json(new { success = true, message = "Product added to cart", cartCount = cartCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding product to cart");
                return Json(new { success = false, message = "An error occurred. Please try again." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(int cartId)
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                var customerId = int.Parse(userId);
                var cartItem = _context.Carts
                    .FirstOrDefault(c => c.CartId == cartId && c.CustId == customerId);

                if (cartItem != null)
                {
                    _context.Carts.Remove(cartItem);
                    _context.SaveChanges();

                    var cartCount = _context.Carts
                        .Where(c => c.CustId == customerId)
                        .Sum(c => c.Quantity);
                    HttpContext.Session.SetInt32("CartCount", cartCount);
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing item from cart");
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(int cartId, int quantity)
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "Please login" });
                }

                var customerId = int.Parse(userId);
                var cartItem = _context.Carts
                    .Include(c => c.Product)
                    .FirstOrDefault(c => c.CartId == cartId && c.CustId == customerId);

                if (cartItem == null || cartItem.Product == null)
                {
                    return Json(new { success = false, message = "Cart item not found" });
                }

                if (quantity <= 0)
                {
                    _context.Carts.Remove(cartItem);
                }
                else if (quantity <= cartItem.Product.StockQuantity)
                {
                    cartItem.Quantity = quantity;
                }
                else
                {
                    return Json(new { success = false, message = "Quantity exceeds stock" });
                }

                _context.SaveChanges();

                var cartCount = _context.Carts
                    .Where(c => c.CustId == customerId)
                    .Sum(c => c.Quantity);
                HttpContext.Session.SetInt32("CartCount", cartCount);

                return Json(new { success = true, cartCount = cartCount });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cart quantity");
                return Json(new { success = false, message = "An error occurred. Please try again." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PlaceOrder()
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                var customerId = int.Parse(userId);
                var customer = _context.Customer.FirstOrDefault(c => c.CustId == customerId);

                var cartItems = _context.Carts
                    .Include(c => c.Product)
                    .Where(c => c.CustId == customerId && c.Product != null && c.Product.IsActive)
                    .ToList();

                if (cartItems == null || !cartItems.Any())
                {
                    return RedirectToAction("Index");
                }

                decimal subtotal = 0m;
                foreach (var item in cartItems)
                {
                    subtotal += item.Product.Price * item.Quantity;
                }

                var tax = Math.Round(subtotal * 0.08m, 2);
                var total = subtotal + tax;

                var order = new Order
                {
                    CustId = customerId,
                    TotalAmount = total,
                    Status = "Processing",
                    ShippingAddress = customer?.Address ?? "Not Provided",
                    PaymentMethod = "CashOnDelivery",
                    OrderDate = DateTime.Now
                };

                _context.Orders.Add(order);
                _context.SaveChanges();

                var orderItems = new List<OrderItem>();
                foreach (var item in cartItems)
                {
                    var oi = new OrderItem
                    {
                        OrderId = order.OrderId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product.Price,
                        SubTotal = item.Product.Price * item.Quantity
                    };
                    orderItems.Add(oi);
                }

                _context.OrderItems.AddRange(orderItems);
                _context.Carts.RemoveRange(cartItems);
                _context.SaveChanges();

                HttpContext.Session.SetInt32("CartCount", 0);

                return RedirectToAction("OrderSuccess", new { id = order.OrderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error placing order");
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public IActionResult OrderSuccess(int id)
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                var customerId = int.Parse(userId);
                var order = _context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .FirstOrDefault(o => o.OrderId == id && o.CustId == customerId);

                if (order == null)
                {
                    return RedirectToAction("Index");
                }

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading order success page");
                return RedirectToAction("Index");
            }
        }
    }
}

