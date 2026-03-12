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
    [Authorize(Roles = "Receptionist")]
    public class ReceptionistController : Controller
    {
        private readonly HotelDbContext _db;
        public ReceptionistController(HotelDbContext db) => _db = db;

        public async Task<IActionResult> Dashboard()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var currentUsername = User.Identity?.Name;
            var currentReceptionist = await _db.Receptionists
                .FirstOrDefaultAsync(r => r.Username == currentUsername);

            var checkinsToday = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.CheckIn == today)
                .ToListAsync();

            var checkoutsToday = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.CheckOut == today)
                .ToListAsync();

            var totalRooms = await _db.Rooms.CountAsync();
            var occupiedRooms = await _db.Rooms.CountAsync(r => r.IsAvailable == false);
            var availableRooms = totalRooms - occupiedRooms;

            var pendingBookings = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.BookingStatusId == 1) // Pending status
                .CountAsync();

            ViewBag.CheckinsToday = checkinsToday;
            ViewBag.CheckoutsToday = checkoutsToday;
            ViewBag.TotalRooms = totalRooms;
            ViewBag.OccupiedRooms = occupiedRooms;
            ViewBag.AvailableRooms = availableRooms;
            ViewBag.PendingBookings = pendingBookings;

            return View();
        }

        public async Task<IActionResult> CheckIn()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var checkinsToday = await _db.Bookings
                .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.BookingStatus)
                .Where(b => b.CheckIn == today)
                .OrderBy(b => b.CheckIn)
                .ToListAsync();

            return View(checkinsToday);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckIn(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found!";
                return RedirectToAction(nameof(CheckIn));
            }

            if (booking.BookingStatusId != 2) // Not confirmed
            {
                TempData["Error"] = "Booking must be confirmed before check-in!";
                return RedirectToAction(nameof(CheckIn));
            }

            if (booking.Room != null)
            {
                booking.Room.IsAvailable = false;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Check-in successful for Booking #{bookingId}";
            return RedirectToAction(nameof(CheckIn));
        }

        public async Task<IActionResult> CheckOut()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var checkoutsToday = await _db.Bookings
                .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.BookingStatus)
                .Where(b => b.CheckOut == today)
                .OrderBy(b => b.CheckOut)
                .ToListAsync();

            return View(checkoutsToday);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckOut(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found!";
                return RedirectToAction(nameof(CheckOut));
            }

            // Check payment including deposit
            var totalPaid = (booking.DepositPaid ?? 0) + booking.Payments.Sum(p => p.Amount ?? 0);
            var totalPrice = booking.TotalPrice ?? 0;

            if (totalPaid < totalPrice)
            {
                TempData["Error"] = $"Payment incomplete! Paid: {totalPaid:N0} VNĐ, Total: {totalPrice:N0} VNĐ";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            booking.BookingStatusId = 4; // Completed
            if (booking.Room != null)
            {
                booking.Room.IsAvailable = true;
                booking.Room.IsUnderMaintenance = false;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Check-out successful for Booking #{bookingId}";
            return RedirectToAction(nameof(CheckOut));
        }

        public async Task<IActionResult> ManageBookings()
        {
            var bookings = await _db.Bookings
                .Include(b => b.Room)
                .ThenInclude(r => r.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.BookingStatus)
                .Where(b => b.BookingStatusId == 1 || b.BookingStatusId == 2) // Pending or Confirmed
                .OrderBy(b => b.CheckIn)
                .ToListAsync();

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found!";
                return RedirectToAction(nameof(ManageBookings));
            }

            if (booking.BookingStatusId != 1) // Not pending
            {
                TempData["Error"] = "Booking is not pending!";
                return RedirectToAction(nameof(ManageBookings));
            }

            if (booking.Room != null && booking.Room.IsAvailable != true)
            {
                TempData["Error"] = "Room is not available!";
                return RedirectToAction(nameof(ManageBookings));
            }

            booking.BookingStatusId = 2;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Booking #{bookingId} confirmed successfully!";
            return RedirectToAction(nameof(ManageBookings));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId, string cancelReason)
        {
            var booking = await _db.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found!";
                return RedirectToAction(nameof(ManageBookings));
            }

            if (booking.BookingStatusId == 3 || booking.BookingStatusId == 4) // Already cancelled or completed
            {
                TempData["Error"] = "Booking cannot be cancelled!";
                return RedirectToAction(nameof(ManageBookings));
            }

            booking.BookingStatusId = 3;
            
            if (booking.Room != null && booking.Room.IsAvailable == false)
            {
                booking.Room.IsAvailable = true;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Booking #{bookingId} cancelled. Reason: {cancelReason}";
            return RedirectToAction(nameof(ManageBookings));
        }

        public async Task<IActionResult> RoomStatus()
        {
            var rooms = await _db.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.Bookings.Where(b => b.BookingStatusId == 2)) // Only confirmed bookings
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();

            return View(rooms);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRoomStatus(int roomId, bool isAvailable, bool isUnderMaintenance)
        {
            var room = await _db.Rooms.FindAsync(roomId);
            
            if (room == null)
            {
                TempData["Error"] = "Room not found!";
                return RedirectToAction(nameof(RoomStatus));
            }

            room.IsAvailable = isAvailable;
            room.IsUnderMaintenance = isUnderMaintenance;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"Room {room.RoomNumber} status updated successfully!";
            return RedirectToAction(nameof(RoomStatus));
        }

        public async Task<IActionResult> DailyReport(DateTime? date = null)
        {
            var selectedDate = DateOnly.FromDateTime(date ?? DateTime.Today);

            var checkins = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.CheckIn == selectedDate)
                .ToListAsync();

            var checkouts = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.CheckOut == selectedDate)
                .ToListAsync();

            var payments = await _db.Payments
                .Include(p => p.Booking)
                .Where(p => p.PaymentDate == selectedDate.ToDateTime(TimeOnly.MinValue))
                .ToListAsync();

            ViewBag.SelectedDate = selectedDate.ToDateTime(TimeOnly.MinValue);
            ViewBag.CheckIns = checkins ?? new List<Booking>();
            ViewBag.CheckOuts = checkouts ?? new List<Booking>();
            ViewBag.Payments = payments ?? new List<Payment>();
            ViewBag.TotalRevenue = (payments ?? new List<Payment>()).Sum(p => p.Amount ?? 0);

            return View();
        }
    }
}
