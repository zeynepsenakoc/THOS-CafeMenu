using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using CafeMenuApp.Models;

namespace CafeMenuApp.Controllers
{
    public class MenuController : Controller
    {
        private readonly CafeMenuContext _context;
        private readonly IMemoryCache _cache;

        public MenuController(CafeMenuContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public IActionResult Index(int cafeId, int? categoryId, string? search, int page = 1, int pageSize = 20)
        {
            if (cafeId <= 0) return RedirectToAction("Index", "Home");

   
            var cacheKey = $"menu_cafe{cafeId}_cat{categoryId}_s{search}_p{page}_s{pageSize}";

            if (!_cache.TryGetValue(cacheKey, out MenuViewModel model))
            {
                var cafe = _context.Cafes.Find(cafeId);
                if (cafe == null) return RedirectToAction("Index", "Home");

                var cafeUserIds = _context.Users.Where(u => u.CafeId == cafeId).Select(u => u.UserId).ToList();

                var query = _context.Products
                    .Include(p => p.Category)
                    .Include(p => p.ProductProperties)
                        .ThenInclude(pp => pp.Property)
                    .Where(p => cafeUserIds.Contains(p.CreatorUserId))
                    .AsQueryable();

                if (categoryId.HasValue)
                    query = query.Where(p => p.CategoryId == categoryId.Value);

           
                if (!string.IsNullOrEmpty(search))
                    query = query.Where(p => p.ProductName.Contains(search));

                var totalItems = query.Count();
                var totalPages = totalItems > 0 ? (int)Math.Ceiling(totalItems / (double)pageSize) : 1;

                var products = query
                    .OrderBy(p => p.ProductName)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var categories = _context.Categories
                    .Where(c => cafeUserIds.Contains(c.CreatorUserId))
                    .OrderBy(c => c.CategoryName)
                    .ToList();

                model = new MenuViewModel
                {
                    Cafe = cafe,
                    CafeId = cafeId,
                    Products = products,
                    Categories = categories,
                    SelectedCategoryId = categoryId,
                    SearchQuery = search,
                    CurrentPage = page,
                    TotalPages = totalPages,
                    PageSize = pageSize
                };

                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(5))
                    .SetSlidingExpiration(TimeSpan.FromMinutes(2));

                _cache.Set(cacheKey, model, cacheOptions);
            }

            return View(model);
        }
    }

    public class MenuViewModel
    {
        public Cafe Cafe { get; set; } = new();
        public int CafeId { get; set; }
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public int? SelectedCategoryId { get; set; }
        public string? SearchQuery { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int PageSize { get; set; }
    }
}