using System;
using System.Linq;
using System.Threading.Tasks;
using HotelBookingSystem.Data;    
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly HotelDbContext _db;
        public AdminController(HotelDbContext db) => _db = db;

        public async Task<IActionResult> RoomList()
        {
            var rooms = await _db.Rooms
                                .Include(r => r.RoomType)
                                .Include(r => r.RoomImages)
                                .ToListAsync();
            return View(rooms);
        }

        public IActionResult CreateRoom()
        {
            ViewData["RoomTypes"] = _db.RoomTypes.ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRoom(Room room)
        {
            if (ModelState.IsValid)
            {
                _db.Add(room);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(RoomList));
            }
            ViewData["RoomTypes"] = _db.RoomTypes.ToList();
            return View(room);
        }

        public async Task<IActionResult> EditRoom(int? id)
        {
            if (id == null) return NotFound();

            var room = await _db.Rooms.FindAsync(id);
            if (room == null) return NotFound();

            ViewData["RoomTypes"] = _db.RoomTypes.ToList();
            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRoom(int id, Room room)
        {
            if (id != room.RoomId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _db.Update(room);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_db.Rooms.Any(e => e.RoomId == id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(RoomList));
            }
            ViewData["RoomTypes"] = _db.RoomTypes.ToList();
            return View(room);
        }

        public async Task<IActionResult> DeleteRoom(int? id)
        {
            if (id == null) return NotFound();

            var room = await _db.Rooms
                                .Include(r => r.RoomType)
                                .Include(r => r.RoomImages)
                                .FirstOrDefaultAsync(r => r.RoomId == id);
            if (room == null) return NotFound();

            return View(room);
        }

        [HttpPost, ActionName("DeleteRoom")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RoomDeleteConfirmed(int id)
        {
            var room = await _db.Rooms.FindAsync(id);
            if (room != null)
            {
                _db.Rooms.Remove(room);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(RoomList));
        }

        public async Task<IActionResult> Dashboard()
        {
            var totalRooms       = await _db.Rooms.CountAsync();

            var availableRooms   = await _db.Rooms.CountAsync(r => r.IsAvailable == true && r.IsUnderMaintenance != true);
            var maintenanceRooms = await _db.Rooms.CountAsync(r => r.IsUnderMaintenance == true);

            var today    = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var revenueToday = await _db.Payments
                .Where(p => p.PaymentDate != null && p.PaymentDate >= today && p.PaymentDate < tomorrow)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            ViewBag.TotalRooms       = totalRooms;
            ViewBag.AvailableRooms   = availableRooms;
            ViewBag.MaintenanceRooms = maintenanceRooms;
            ViewBag.RevenueToday     = revenueToday;

            return View();
        }
    }
}
