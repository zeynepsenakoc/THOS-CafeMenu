using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using CafeMenuApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeMenuApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly string _connectionString;
        private readonly CafeMenuContext _context;

        public AccountController(IConfiguration configuration, CafeMenuContext context)
        {
            _connectionString = configuration.GetConnectionString("CafeMenuConnection")!;
            _context = context;
        }

        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
                return RedirectToAction("Index", "Admin");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("sp_ValidateUser", connection);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@Password", password);
            
            connection.Open();
            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                HttpContext.Session.SetInt32("UserId", reader.GetInt32(0));
                HttpContext.Session.SetString("FullName", reader.GetString(1) + " " + reader.GetString(2));
                HttpContext.Session.SetString("Username", reader.GetString(3));
                return RedirectToAction("Index", "Admin");
            }
            
            ViewBag.Error = "Kullanıcı adı veya şifre hatalı.";
            return View();
        }

        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
                return RedirectToAction("Index", "Admin");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(string cafeName, string description, string name, string surname, string username, string password)
        {
            if (_context.Users.Any(u => u.Username == username))
            {
                ViewBag.Error = "Bu kullanıcı adı zaten alınmış.";
                return View();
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

            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                DECLARE @Salt UNIQUEIDENTIFIER = NEWID();
                DECLARE @Hash VARBINARY(MAX) = HASHBYTES('SHA2_512', @Password + CAST(@Salt AS NVARCHAR(36)));
                INSERT INTO Users (Name, Surname, Username, HashPassword, SaltPassword, CafeId, IsOwner)
                VALUES (@Name, @Surname, @Username, @Hash, @Salt, @CafeId, 1);
                SELECT SCOPE_IDENTITY();";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Surname", surname);
            command.Parameters.AddWithValue("@Username", username);
            command.Parameters.AddWithValue("@Password", password);
            command.Parameters.AddWithValue("@CafeId", cafe.CafeId);

            connection.Open();
            var newUserId = Convert.ToInt32(command.ExecuteScalar());

            HttpContext.Session.SetInt32("UserId", newUserId);
            HttpContext.Session.SetString("FullName", name + " " + surname);
            HttpContext.Session.SetString("Username", username);

            return RedirectToAction("Index", "Admin");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}