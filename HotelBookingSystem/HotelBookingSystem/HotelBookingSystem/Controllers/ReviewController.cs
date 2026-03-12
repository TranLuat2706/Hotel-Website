using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers
{
    [Authorize(Roles = "Admin")] 
    public class ReviewController : Controller
    {
        private readonly HotelDbContext _db;
        public ReviewController(HotelDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var reviews = await _db.Reviews
                .Include(r => r.CustomerInfo)
                .Include(r => r.Room)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }
    }
}