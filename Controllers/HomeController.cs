using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CafeMenuApp.Models;

namespace CafeMenuApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly CafeMenuContext _context;

        public HomeController(CafeMenuContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var cafes = _context.Cafes.Where(c => c.IsActive && c.CafeId != 1).ToList();
            return View(cafes);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}