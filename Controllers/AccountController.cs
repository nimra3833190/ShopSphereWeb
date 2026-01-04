using Microsoft.AspNetCore.Mvc;
using ShopSphereWeb.Controllers;
using ShopSphereWeb.Models;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace ShopSphereWeb.Controllers
{
    public class AccountController : Controller
    {
        private readonly ShopWebDbContext _context;
        private readonly ILogger<AccountController> _logger;

        public AccountController(ShopWebDbContext context, ILogger<AccountController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string Email, string Password, bool RememberMe = false)
        {
            if (string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password))
            {
                ViewBag.Error = "Email and Password are required.";
                return View();
            }

            var customer = _context.Customer.FirstOrDefault(c => c.Email == Email);
            if (customer == null)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            // Verify password
            if (!VerifyPassword(Password, customer.password))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            // Set session
            HttpContext.Session.SetString("UserId", customer.CustId.ToString());
            HttpContext.Session.SetString("UserEmail", customer.Email);
            HttpContext.Session.SetString("UserName", $"{customer.FName} {customer.LName}");

            // Update cart count
            var cartCount = _context.Carts
                .Where(c => c.CustId == customer.CustId)
                .Sum(c => c.Quantity);
            HttpContext.Session.SetInt32("CartCount", cartCount);

            if (RememberMe)
            {
                var cookieOptions = new CookieOptions
                {
                    Expires = DateTime.Now.AddDays(30),
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict
                };
                Response.Cookies.Append("RememberMe", customer.CustId.ToString(), cookieOptions);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(string FirstName, string LastName, string Email, string PhoneNumber, string Password, string ConfirmPassword, string Address = "")
        {
            // Validation
            if (string.IsNullOrWhiteSpace(FirstName))
            {
                ViewBag.Error = "First Name is required.";
                return View();
            }

            if (!Regex.IsMatch(FirstName.Trim(), @"^[A-Za-z]+$"))
            {
                ViewBag.Error = "First Name may only contain alphabetic characters.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(LastName))
            {
                ViewBag.Error = "Last Name is required.";
                return View();
            }

            if (!Regex.IsMatch(LastName.Trim(), @"^[A-Za-z]+$"))
            {
                ViewBag.Error = "Last Name may only contain alphabetic characters.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(Email) || !Email.Contains("@"))
            {
                ViewBag.Error = "Valid Email is required.";
                return View();
            }

            // Ensure phone is digits only and has exactly 10 digits
            if (string.IsNullOrWhiteSpace(PhoneNumber) || !Regex.IsMatch(PhoneNumber.Trim(), @"^\d{10}$"))
            {
                ViewBag.Error = "Valid 10-digit Phone Number (digits only) is required.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(Password) || Password.Length < 4)
            {
                ViewBag.Error = "Password must be at least 8 characters long.";
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            // Check if email already exists
            if (_context.Customer.Any(c => c.Email == Email))
            {
                ViewBag.Error = "Email already registered. Please use a different email.";
                return View();
            }

            // Hash password
            string hashedPassword = HashPassword(Password);

            // Create new customer
            var newCustomer = new DataModel
            {
                FName = FirstName.Trim(),
                LName = LastName.Trim(),
                Email = Email.Trim().ToLower(),
                Phone = PhoneNumber.Trim(),
                password = hashedPassword,
                CNPass = hashedPassword, // Store hashed password in both fields
                Address = string.IsNullOrWhiteSpace(Address) ? "Not provided" : Address.Trim()
            };

            try
            {
                _context.Customer.Add(newCustomer);
                _context.SaveChanges();

                // Auto login after registration
                HttpContext.Session.SetString("UserId", newCustomer.CustId.ToString());
                HttpContext.Session.SetString("UserEmail", newCustomer.Email);
                HttpContext.Session.SetString("UserName", $"{newCustomer.FName} {newCustomer.LName}");
                HttpContext.Session.SetInt32("CartCount", 0);

                return RedirectToAction("Index", "Home");
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error registering user");
                ViewBag.Error = "Database error: " + dbEx.InnerException?.Message ?? dbEx.Message;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering user: {Message}", ex.Message);
                ViewBag.Error = $"An error occurred during registration: {ex.Message}";
                return View();
            }
        }

        public IActionResult Profile()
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

                if (customer == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get order history
                var orders = _context.Orders
                    .Where(o => o.CustId == customerId)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                ViewBag.Orders = orders ?? new List<Order>();
                
                var adminEmail = HttpContext.Session.GetString("UserEmail") ?? string.Empty;
                var isAdmin = adminEmail.Equals("admin@shopsphere.com", StringComparison.OrdinalIgnoreCase);
                ViewBag.IsAdmin = isAdmin;
                if (isAdmin)
                {
                    var adminProducts = _context.Products
                        .OrderByDescending(p => p.CreatedDate)
                        .Take(10)
                        .ToList();
                    ViewBag.AdminProducts = adminProducts;
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading profile");
                return RedirectToAction("Login", "Account");
            }
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            Response.Cookies.Delete("RememberMe");
            return RedirectToAction("Index", "Home");
        }

        // Helper methods for password hashing
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private bool VerifyPassword(string password, string hashedPassword)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hashedPassword;
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
