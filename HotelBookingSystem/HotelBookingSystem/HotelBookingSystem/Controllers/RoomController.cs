using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers
{
    public class RoomController : Controller
    {
        private readonly HotelDbContext _context;
        private string? CurrentUser => User?.Identity?.Name;

        public RoomController(HotelDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .ToListAsync();

            ViewBag.AdultsList = new SelectList(Enumerable.Range(1, 6));
            ViewBag.ChildrensList = new SelectList(Enumerable.Range(0, 6));
            return View(rooms); 
        }

        // ==================== CRUD chỉ Admin ====================

        // GET: Room/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomTypeName");
            ViewData["Username"] = new SelectList(_context.Accounts, "Username", "Username");
            return View();
        }

        // POST: Room/Create
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Room room)
        {
            if (string.IsNullOrWhiteSpace(room.Username) && !string.IsNullOrWhiteSpace(CurrentUser))
                room.Username = CurrentUser;

            if (ModelState.IsValid)
            {
                await SaveRoomImageAsync(room);
                _context.Add(room);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomTypeName", room.RoomTypeId);
            ViewData["Username"] = new SelectList(_context.Accounts, "Username", "Username", room.Username);
            return View(room);
        }

        // GET: Room/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms.Include(r => r.RoomImages).FirstOrDefaultAsync(r => r.RoomId == id);
            if (room == null) return NotFound();

            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomTypeName", room.RoomTypeId);
            ViewData["Username"] = new SelectList(_context.Accounts, "Username", "Username", room.Username);
            return View(room);
        }

        // POST: Room/Edit/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Room room)
        {
            if (id != room.RoomId) return NotFound();

            if (string.IsNullOrWhiteSpace(room.Username))
            {
                var old = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.RoomId == id);
                if (old != null) room.Username = old.Username;
            }

            if (ModelState.IsValid)
            {
                await SaveRoomImageAsync(room, true);

                try
                {
                    _context.Update(room);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoomExists(room.RoomId)) return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["RoomTypeId"] = new SelectList(_context.RoomTypes, "RoomTypeId", "RoomTypeName", room.RoomTypeId);
            ViewData["Username"] = new SelectList(_context.Accounts, "Username", "Username", room.Username);
            return View(room);
        }

        // GET: Room/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.UsernameNavigation)
                .FirstOrDefaultAsync(m => m.RoomId == id);

            if (room == null) return NotFound();

            return View(room);
        }

        // POST: Room/Delete/5
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room != null)
            {
                _context.Rooms.Remove(room);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool RoomExists(int id) => _context.Rooms.Any(e => e.RoomId == id);

        // ==================== Helper: Upload ảnh ====================
        private async Task SaveRoomImageAsync(Room room, bool isEdit = false)
        {
            if (room.MainImageFile != null && room.MainImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "rooms");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = Guid.NewGuid() + Path.GetExtension(room.MainImageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await room.MainImageFile.CopyToAsync(stream);
                }

                if (isEdit)
                {
                    var oldMain = await _context.RoomImages
                        .Where(i => i.RoomId == room.RoomId && i.IsMain == true)
                        .ToListAsync();

                    foreach (var img in oldMain)
                        _context.RoomImages.Remove(img);
                }

                var mainImage = new RoomImage
                {
                    RoomId = room.RoomId,
                    ImageUrl = "/img/rooms/" + fileName,
                    IsMain = true,
                    Room = isEdit ? null : room
                };

                _context.RoomImages.Add(mainImage);
            }
        }
    }
}
