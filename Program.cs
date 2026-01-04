using Microsoft.EntityFrameworkCore;
using ShopSphereWeb.Models;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ShopWebDbContext>(options =>
options.UseSqlServer(builder.Configuration.GetConnectionString("Devconnection")));

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

// Seed database with initial data and update schema
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ShopWebDbContext>();
        
        // Apply pending migrations
        try
        {
            context.Database.Migrate();
        }
        catch (Exception migrateEx)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(migrateEx, "Migration warning (database may already be up to date)");
            // If migration fails, try EnsureCreated as fallback
            try
            {
                context.Database.EnsureCreated();
            }
            catch
            {
                // Database already exists, continue
            }
        }
        
        // Update password columns if they exist with old schema
        try
        {
            context.Database.ExecuteSqlRaw(@"
                IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'password' 
                           AND CHARACTER_MAXIMUM_LENGTH < 100)
                BEGIN
                    ALTER TABLE Customer ALTER COLUMN password Varchar(100) NOT NULL;
                END
            ");
            
            context.Database.ExecuteSqlRaw(@"
                IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'CNPass' 
                           AND CHARACTER_MAXIMUM_LENGTH < 100)
                BEGIN
                    ALTER TABLE Customer ALTER COLUMN CNPass Varchar(100) NOT NULL;
                END
            ");
            
            // Make Address nullable if it's not already
            context.Database.ExecuteSqlRaw(@"
                IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'Address' 
                           AND IS_NULLABLE = 'NO')
                BEGIN
                    ALTER TABLE Customer ALTER COLUMN Address Varchar(50) NULL;
                END
            ");
        }
        catch (Exception schemaEx)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(schemaEx, "Schema update warning (this is normal if columns are already updated)");
        }
        
        SeedData(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

// Map routes for all controllers
app.MapControllerRoute(
    name: "FirstWeb",
    pattern: "FirstWeb/{action=Index}/{id?}",
    defaults: new { controller = "FirstWeb" });

app.MapControllerRoute(
    name: "Account",
    pattern: "Account/{action=Index}/{id?}",
    defaults: new { controller = "Account" });

app.MapControllerRoute(
    name: "Home",
    pattern: "Home/{action=Index}/{id?}",
    defaults: new { controller = "Home" });

app.MapControllerRoute(
    name: "Product",
    pattern: "Product/{action=Index}/{id?}",
    defaults: new { controller = "Product" });

app.MapControllerRoute(
    name: "Product",
    pattern: "Product/{action=Index}/{id?}",
    defaults: new { controller = "Product" });

app.MapControllerRoute(
    name: "Admin",
    pattern: "Admin/{action=Dashboard}/{id?}",
    defaults: new { controller = "Admin" });

// Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Seed data method
static void SeedData(ShopWebDbContext context)
{
    // Check if products already exist
    if (!context.Products.Any())
    {
        var products = new List<Product>
        {
            new Product
            {
                ProductName = "Wireless Headphones",
                Description = "Premium quality wireless headphones with noise cancellation",
                Price = 199.99m,
                DiscountPrice = 149.99m,
                StockQuantity = 50,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Smart Watch",
                Description = "Feature-rich smartwatch with fitness tracking",
                Price = 299.99m,
                DiscountPrice = 249.99m,
                StockQuantity = 30,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Laptop Backpack",
                Description = "Durable laptop backpack with multiple compartments",
                Price = 79.99m,
                DiscountPrice = 59.99m,
                StockQuantity = 100,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Wireless Mouse",
                Description = "Ergonomic wireless mouse with long battery life",
                Price = 39.99m,
                DiscountPrice = 29.99m,
                StockQuantity = 75,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1527814050087-3793815479db?w=500&h=500&fit=crop",
                IsActive = true
            },
          
            new Product
            {
                ProductName = "Phone Case",
                Description = "Protective phone case with shock absorption",
                Price = 24.99m,
                DiscountPrice = 19.99m,
                StockQuantity = 150,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1601972602237-8c79241e468b?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Gaming Keyboard",
                Description = "Mechanical gaming keyboard with RGB backlight",
                Price = 129.99m,
                DiscountPrice = 99.99m,
                StockQuantity = 40,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1541140532154-b024d705b90a?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Bluetooth Speaker",
                Description = "Portable Bluetooth speaker with 360-degree sound",
                Price = 89.99m,
                DiscountPrice = 69.99m,
                StockQuantity = 60,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1608043152269-423dbba4e7e1?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Designer Sunglasses",
                Description = "Stylish designer sunglasses with UV protection",
                Price = 199.99m,
                DiscountPrice = 159.99m,
                StockQuantity = 45,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1511499767150-a48a237f0083?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Running Shoes",
                Description = "Comfortable running shoes with cushioned sole",
                Price = 119.99m,
                DiscountPrice = 89.99m,
                StockQuantity = 72,
                Category = "Footwear",
                ImageUrl = "https://images.unsplash.com/photo-1542291026-7eec264c27ff?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Leather Watch",
                Description = "Minimalist leather watch with classic design",
                Price = 229.99m,
                DiscountPrice = 189.99m,
                StockQuantity = 35,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Premium Backpack",
                Description = "Stylish premium backpack for daily use",
                Price = 119.99m,
                DiscountPrice = 89.99m,
                StockQuantity = 50,
                Category = "Bags",
                ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Wireless Earbuds",
                Description = "True wireless earbuds with noise cancellation",
                Price = 149.99m,
                DiscountPrice = 119.99m,
                StockQuantity = 80,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1590658268037-6bf12165a8df?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Smartphone Stand",
                Description = "Adjustable smartphone stand for desk use",
                Price = 29.99m,
                DiscountPrice = 24.99m,
                StockQuantity = 120,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1601972602237-8c79241e468b?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Laptop Stand",
                Description = "Ergonomic laptop stand for better posture",
                Price = 49.99m,
                DiscountPrice = 39.99m,
                StockQuantity = 90,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Desk Lamp",
                Description = "Modern LED desk lamp with adjustable brightness",
                Price = 79.99m,
                DiscountPrice = 59.99m,
                StockQuantity = 65,
                Category = "Home",
                ImageUrl = "https://images.unsplash.com/photo-1507473885765-e6ed057f782c?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "T-Shirt",
                Description = "Comfortable cotton t-shirt in various colors",
                Price = 39.99m,
                DiscountPrice = 29.99m,
                StockQuantity = 203,
                Category = "Fashion",
                ImageUrl = "https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Gaming Keyboard",
                Description = "Mechanical gaming keyboard with RGB backlight",
                Price = 129.99m,
                DiscountPrice = 99.99m,
                StockQuantity = 40,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1541140532154-b024d705b90a?w=500&h=500&fit=crop",
                IsActive = true
            },
            new Product
            {
                ProductName = "Bluetooth Speaker",
                Description = "Portable Bluetooth speaker with 360-degree sound",
                Price = 89.99m,
                DiscountPrice = 69.99m,
                StockQuantity = 60,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1608043152269-423dbba4e7e1?w=500&h=500&fit=crop",
                IsActive = true
            },
             new Product
            {
                ProductName = "USB-C Cable",
                Description = "Fast charging USB-C cable, 6 feet",
                Price = 19.99m,
                StockQuantity = 200,
                Category = "Accessories",
                ImageUrl = "https://unsplash.com/photos/white-usb-cable-on-black-surface-dYocS1QjjvI",
                IsActive = true
            },
            new Product
{
    ProductName = "Sneaker Shoes",
    Description = "Comfortable stylish sneakers",
    Price = 89.99m,
    DiscountPrice = 69.99m,
    StockQuantity = 60,
    Category = "Footwear",
    ImageUrl = "/Picture/Sneaker.png",
    IsActive = true
},
             new Product
{
    ProductName = "Mahroon Maxi",
    Description = "Comfortable stylish Maxi",
    Price = 89.99m,
    DiscountPrice = 69.99m,
    StockQuantity = 60,
    Category = "Fasion",
    ImageUrl = "/Picture/MahroonMaxi.png",
    IsActive = true
}

      };

        context.Products.AddRange(products);
        context.SaveChanges();
    }
}
