using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CafeMenuApp.Models;

namespace CafeMenuApp.Controllers
{
    public class AdminController : Controller
    {
        private readonly CafeMenuContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminController(CafeMenuContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private bool IsLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }

        private int GetUserId()
        {
            return HttpContext.Session.GetInt32("UserId")!.Value;
        }

        private bool IsAdmin()
        {
            return GetUserId() == 1;
        }

        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            
            ViewBag.FullName = HttpContext.Session.GetString("FullName");
            var userId = GetUserId();

            if (userId == 1) 
            {
                ViewBag.IsSuperAdmin = true;
                ViewBag.TotalCafes = _context.Cafes.Count(c => c.CafeId != 1);
                ViewBag.TotalUsers = _context.Users.Count(u => u.UserId != 1);
                ViewBag.TotalProducts = _context.Products.Count();
                
                var cafeChartData = _context.Cafes
                    .Where(c => c.CafeId != 1)
                    .Select(c => new { 
                        c.CafeName, 
                        Count = _context.Products.Count(p => p.CreatorUser!.CafeId == c.CafeId) 
                    }).ToList();
                    
                ViewBag.ChartLabels = cafeChartData.Select(x => x.CafeName).ToList();
                ViewBag.ChartData = cafeChartData.Select(x => x.Count).ToList();
            }
            else 
            {
                ViewBag.IsSuperAdmin = false;
                ViewBag.CategoryCount = _context.Categories.Count(c => c.CreatorUserId == userId);
                ViewBag.ProductCount = _context.Products.Count(p => p.CreatorUserId == userId);
                
                var chartData = _context.Categories
                    .Where(c => c.CreatorUserId == userId)
                    .Select(c => new { c.CategoryName, Count = c.Products.Count(p => p.CategoryId == c.CategoryId) })
                    .ToList();
                    
                ViewBag.ChartLabels = chartData.Select(x => x.CategoryName).ToList();
                ViewBag.ChartData = chartData.Select(x => x.Count).ToList();

                var recentProducts = _context.Products
                    .Where(p => p.CreatorUserId == userId)
                    .OrderByDescending(p => p.CreatedDate)
                    .Take(5)
                    .ToList();
                    
                ViewBag.PriceLabels = recentProducts.Select(p => p.ProductName).ToList();
                ViewBag.PriceData = recentProducts.Select(p => p.Price).ToList();
            }

            return View();
        }

        public IActionResult Categories()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var categories = _context.Categories
                .Where(c => c.CreatorUserId == GetUserId())
                .Include(c => c.ParentCategory)
                .OrderBy(c => c.CategoryName)
                .ToList();
            return View(categories);
        }

        public IActionResult CreateCategory()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            ViewBag.ParentCategories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(Category category)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            category.CreatorUserId = GetUserId();
            category.CreatedDate = DateTime.Now;

            ModelState.Remove("CreatorUser");
            ModelState.Remove("ParentCategory");

            if (ModelState.IsValid)
            {
                _context.Categories.Add(category);
                _context.SaveChanges();
                return RedirectToAction("Categories");
            }

            ViewBag.ParentCategories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName");
            return View(category);
        }

        public IActionResult EditCategory(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var category = _context.Categories.Find(id);
            if (category == null || category.CreatorUserId != GetUserId()) return NotFound();

            ViewBag.ParentCategories = new SelectList(
                _context.Categories.Where(c => c.CategoryId != id && c.CreatorUserId == GetUserId()).ToList(),
                "CategoryId", "CategoryName", category.ParentCategoryId);
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(Category category)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            ModelState.Remove("CreatorUser");
            ModelState.Remove("ParentCategory");

            if (ModelState.IsValid)
            {
                var existing = _context.Categories.AsNoTracking().FirstOrDefault(c => c.CategoryId == category.CategoryId);
                if (existing == null || existing.CreatorUserId != GetUserId()) return NotFound();

                category.CreatorUserId = existing.CreatorUserId;
                category.CreatedDate = existing.CreatedDate;
                _context.Update(category);
                _context.SaveChanges();
                return RedirectToAction("Categories");
            }

            ViewBag.ParentCategories = new SelectList(
                _context.Categories.Where(c => c.CategoryId != category.CategoryId && c.CreatorUserId == GetUserId()).ToList(),
                "CategoryId", "CategoryName", category.ParentCategoryId);
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteCategory(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var category = _context.Categories.Find(id);
            if (category != null && category.CreatorUserId == GetUserId())
            {
                category.IsDeleted = true;
                _context.SaveChanges();
            }
            return RedirectToAction("Categories");
        }

        public IActionResult Products()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var products = _context.Products
                .Where(p => p.CreatorUserId == GetUserId())
                .Include(p => p.Category)
                .OrderByDescending(p => p.CreatedDate)
                .ToList();
            return View(products);
        }

        public IActionResult CreateProduct()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            ViewBag.Categories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProduct(Product product, IFormFile? imageFile)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            product.CreatorUserId = GetUserId();
            product.CreatedDate = DateTime.Now;

            ModelState.Remove("CreatorUser");
            ModelState.Remove("Category");
            ModelState.Remove("imageFile");

            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var ext = Path.GetExtension(imageFile.FileName).ToLower();
                    if (allowed.Contains(ext))
                    {
                        var fileName = Guid.NewGuid() + ext;
                        var path = Path.Combine(_env.WebRootPath, "uploads", fileName);
                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        using var stream = new FileStream(path, FileMode.Create);
                        imageFile.CopyTo(stream);
                        product.ImagePath = "/uploads/" + fileName;
                    }
                }

                _context.Products.Add(product);
                _context.SaveChanges();
                return RedirectToAction("Products");
            }

            ViewBag.Categories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName");
            return View(product);
        }

        public IActionResult EditProduct(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(id);
            if (product == null || product.CreatorUserId != GetUserId()) return NotFound();

            ViewBag.Categories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProduct(Product product, IFormFile? imageFile)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            ModelState.Remove("CreatorUser");
            ModelState.Remove("Category");
            ModelState.Remove("imageFile");

            if (ModelState.IsValid)
            {
                var existing = _context.Products.AsNoTracking().FirstOrDefault(p => p.ProductId == product.ProductId);
                if (existing == null || existing.CreatorUserId != GetUserId()) return NotFound();

                product.CreatorUserId = existing.CreatorUserId;
                product.CreatedDate = existing.CreatedDate;

                if (imageFile != null && imageFile.Length > 0)
                {
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var ext = Path.GetExtension(imageFile.FileName).ToLower();
                    if (allowed.Contains(ext))
                    {
                        var fileName = Guid.NewGuid() + ext;
                        var path = Path.Combine(_env.WebRootPath, "uploads", fileName);
                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        using var stream = new FileStream(path, FileMode.Create);
                        imageFile.CopyTo(stream);
                        product.ImagePath = "/uploads/" + fileName;
                    }
                }
                else
                {
                    product.ImagePath = existing.ImagePath;
                }

                _context.Update(product);
                _context.SaveChanges();
                return RedirectToAction("Products");
            }

            ViewBag.Categories = new SelectList(
                _context.Categories.Where(c => c.CreatorUserId == GetUserId()).ToList(), "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteProduct(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(id);
            if (product != null && product.CreatorUserId == GetUserId())
            {
                product.IsDeleted = true;
                _context.SaveChanges();
            }
            return RedirectToAction("Products");
        }

        public IActionResult Properties()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var properties = _context.Properties.Where(p => p.CreatorUserId == GetUserId()).OrderBy(p => p.Key).ToList();
            return View(properties);
        }

        public IActionResult CreateProperty()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProperty(Property property)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            
            property.CreatorUserId = GetUserId(); 
            
            if (ModelState.IsValid)
            {
                _context.Properties.Add(property);
                _context.SaveChanges();
                return RedirectToAction("Properties");
            }
            return View(property);
        }

        public IActionResult EditProperty(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var property = _context.Properties.Find(id);
            if (property == null) return NotFound();
            return View(property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProperty(Property property)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            
            if (ModelState.IsValid)
            {
                var existing = _context.Properties.AsNoTracking().FirstOrDefault(p => p.PropertyId == property.PropertyId);
                if (existing == null) return NotFound();
                
                property.CreatorUserId = existing.CreatorUserId; 
                
                _context.Update(property);
                _context.SaveChanges();
                return RedirectToAction("Properties");
            }
            return View(property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteProperty(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var property = _context.Properties.Find(id);
            if (property != null)
            {
                _context.Properties.Remove(property);
                _context.SaveChanges();
            }
            return RedirectToAction("Properties");
        }

        public IActionResult ProductProperties(int productId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(productId);
            if (product == null || product.CreatorUserId != GetUserId()) return NotFound();

            var assigned = _context.ProductProperties
                .Where(pp => pp.ProductId == productId)
                .Include(pp => pp.Property)
                .ToList();

            ViewBag.Product = product;
            ViewBag.AllProperties = _context.Properties.Where(p => p.CreatorUserId == GetUserId()).ToList();
            
            return View(assigned);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddProductProperty(int productId, int propertyId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(productId);
            if (product == null || product.CreatorUserId != GetUserId()) return NotFound();

            var exists = _context.ProductProperties
                .Any(pp => pp.ProductId == productId && pp.PropertyId == propertyId);

            if (!exists)
            {
                _context.ProductProperties.Add(new ProductProperty
                {
                    ProductId = productId,
                    PropertyId = propertyId
                });
                _context.SaveChanges();
            }
            return RedirectToAction("ProductProperties", new { productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveProductProperty(int id, int productId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var product = _context.Products.Find(productId);
            if (product == null || product.CreatorUserId != GetUserId()) return NotFound();

            var pp = _context.ProductProperties.Find(id);
            if (pp != null)
            {
                _context.ProductProperties.Remove(pp);
                _context.SaveChanges();
            }
            return RedirectToAction("ProductProperties", new { productId });
        }

        public IActionResult Users()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (GetUserId() != 1) return RedirectToAction("Index"); 
            
            var users = _context.Users.Include(u => u.Cafe).ToList();
            return View(users);
        }

        public IActionResult CreateUser()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (GetUserId() != 1) return RedirectToAction("Index");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateUser(string cafeName, string description, string name, string surname, string username, string password)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (GetUserId() != 1) return RedirectToAction("Index");

            if (_context.Users.Any(u => u.Username == username))
            {
                TempData["Error"] = "Bu kullanıcı adı zaten alınmış.";
                return RedirectToAction("CreateUser");
            }

        
            var cafe = new Cafe
            {
                CafeName = cafeName,
                Description = description,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            
            _context.Cafes.Add(cafe);
            _context.SaveChanges(); 

       
            using var connection = new Microsoft.Data.SqlClient.SqlConnection(_context.Database.GetConnectionString());
            string sql = @"
                DECLARE @Salt UNIQUEIDENTIFIER = NEWID();
                DECLARE @Hash VARBINARY(MAX) = HASHBYTES('SHA2_512', @Password + CAST(@Salt AS NVARCHAR(36)));
                INSERT INTO Users (Name, Surname, Username, HashPassword, SaltPassword, CafeId, IsOwner)
                VALUES (@Name, @Surname, @Username, @Hash, @Salt, @CafeId, 1);";

            using var command = new Microsoft.Data.SqlClient.SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Surname", surname);
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@Password", password);
            command.Parameters.AddWithValue("@CafeId", cafe.CafeId);

            connection.Open();
            command.ExecuteNonQuery();

            TempData["Success"] = "Yeni işletme ve yönetici başarıyla eklendi!";
            return RedirectToAction("Users");
        }

        public IActionResult EditUser(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsAdmin()) return RedirectToAction("Index");
            var user = _context.Users.Find(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditUser(int userId, string name, string surname, string username, string? newPassword)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsAdmin()) return RedirectToAction("Index");

            var user = _context.Users.Find(userId);
            if (user == null) return NotFound();

            user.Name = name;
            user.Surname = surname;
            user.Username = username;

            if (!string.IsNullOrEmpty(newPassword))
            {
                using var connection = new Microsoft.Data.SqlClient.SqlConnection(
                    _context.Database.GetConnectionString());
                connection.Open();

                using var deleteCmd = new Microsoft.Data.SqlClient.SqlCommand(
                    "DELETE FROM Users WHERE UserId = @Id", connection);
                deleteCmd.Parameters.AddWithValue("@Id", userId);
                deleteCmd.ExecuteNonQuery();

                using var createCmd = new Microsoft.Data.SqlClient.SqlCommand("sp_CreateUser", connection);
                createCmd.CommandType = System.Data.CommandType.StoredProcedure;
                createCmd.Parameters.AddWithValue("@Name", name);
                createCmd.Parameters.AddWithValue("@Surname", surname);
                createCmd.Parameters.AddWithValue("@Username", username);
                createCmd.Parameters.AddWithValue("@Password", newPassword);
                createCmd.ExecuteNonQuery();
            }
            else
            {
                _context.SaveChanges();
            }

            return RedirectToAction("Users");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteUser(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (GetUserId() != 1) return RedirectToAction("Index");

            if (id == 1)
            {
                TempData["Error"] = "Süper Admin olarak sistemin ana hesabını silemezsiniz.";
                return RedirectToAction("Users");
            }

            var user = _context.Users.Find(id);
            if (user != null)
            {
            
                var cafe = _context.Cafes.Find(user.CafeId);
                if (cafe != null && cafe.CafeId != 1)
                {
                    cafe.IsActive = false;
                }

              
                var userProducts = _context.Products.Where(p => p.CreatorUserId == id).ToList();
                foreach (var product in userProducts)
                {
                    product.IsDeleted = true;
                }

                
                var userCategories = _context.Categories.Where(c => c.CreatorUserId == id).ToList();
                foreach (var cat in userCategories)
                {
                    cat.IsDeleted = true;
                }

                
                user.HashPassword = Array.Empty<byte>(); 
                
                _context.SaveChanges();

                TempData["Success"] = "İşletme pasife alındı ve tüm menü verileri (Soft Delete) ile arşive kaldırıldı.";
            }

            return RedirectToAction("Users");
        }

        [HttpGet]
        public IActionResult CafeSettings()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (GetUserId() == 1) return RedirectToAction("Index"); // Süper adminin kafesi yok

            var user = _context.Users.Include(u => u.Cafe).FirstOrDefault(u => u.UserId == GetUserId());
            if (user == null || user.Cafe == null) return NotFound();

            return View(user.Cafe);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CafeSettings(Cafe model, IFormFile? logoFile)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            
            var user = _context.Users.Include(u => u.Cafe).FirstOrDefault(u => u.UserId == GetUserId());
            if (user == null || user.Cafe == null) return NotFound();

            var cafe = user.Cafe;
            cafe.CafeName = model.CafeName;
            cafe.Description = model.Description;

            if (logoFile != null && logoFile.Length > 0)
            {
               
                if (logoFile.Length > 2097152) 
                {
                    TempData["Error"] = "Güvenlik İhlali: Yüklenen logo 2MB'tan büyük olamaz. Sunucu yorulmasını engellemek için işlem reddedildi.";
                    return View(cafe);
                }

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = System.IO.Path.GetExtension(logoFile.FileName).ToLower();
                
                if (allowed.Contains(ext))
                {
                    var fileName = Guid.NewGuid() + ext;
                    var path = System.IO.Path.Combine(_env.WebRootPath, "uploads", fileName);
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                    
                    using var stream = new System.IO.FileStream(path, System.IO.FileMode.Create);
                    logoFile.CopyTo(stream);
                    cafe.LogoPath = "/uploads/" + fileName;
                }
                else
                {
                    TempData["Error"] = "Sadece .jpg, .png ve .webp formatlarına izin verilmektedir.";
                    return View(cafe);
                }
            }

            _context.Update(cafe);
            _context.SaveChanges();
            
            TempData["Success"] = "İşletme profili ve logo başarıyla güncellendi.";
            return RedirectToAction("CafeSettings");
        }
    }
}