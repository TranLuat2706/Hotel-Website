using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace HotelBookingSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly HotelDbContext _context;

        public HomeController(ILogger<HomeController> logger, HotelDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        private bool IsAdmin => User.IsInRole("Admin");
        private string? CurrentUser => User?.Identity?.Name;

        private const int STATUS_PENDING = 1;
        private const int STATUS_CONFIRMED = 2;
        private const int STATUS_CANCELLED = 3;
        private const int STATUS_COMPLETED = 4;

        // Deposit & Payment Constants (đồng bộ với BookingController)
        private const decimal DEPOSIT_PERCENTAGE = 0.30m; // 30% deposit
        private const int DEPOSIT_DEADLINE_HOURS = 24;
        private const int PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN = 48;

        private async Task SetProfileLinkAsync()
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
            {
                var username = User.Identity.Name;
                var customer = await _context.CustomerInfos.FirstOrDefaultAsync(c => c.Username == username);

                if (customer == null)
                {
                    ViewBag.ProfileAction = "Create";
                }
                else
                {
                    ViewBag.ProfileAction = "Details";
                }

                ViewBag.ProfileUsername = username;
            }
        }

        public async Task<IActionResult> Index()
        {
            await SetProfileLinkAsync();

            var rooms = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .Where(r => r.IsAvailable && !r.IsUnderMaintenance)
                .ToListAsync();

            return View(rooms);
        }

        public async Task<IActionResult> Details(int id)
        {
            await SetProfileLinkAsync();

            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .FirstOrDefaultAsync(r => r.RoomId == id);

            if (room == null) return NotFound();
            return View(room);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [Authorize]
        public async Task<IActionResult> RoomList()
        {
            await SetProfileLinkAsync();

            var rooms = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .ToListAsync();

            ViewBag.AdultsList = new SelectList(Enumerable.Range(1, 6));
            ViewBag.ChildrensList = new SelectList(Enumerable.Range(0, 6));
            return View(rooms);
        }

        [Authorize]
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CheckAvailable(DateTime checkInDate, DateTime checkOutDate, int adults, int children, decimal maxPrice)
        {
            await SetProfileLinkAsync();

            var rooms = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .Where(r => r.IsAvailable
                            && !r.IsUnderMaintenance
                            && (r.MaxAdults ?? 0) >= adults
                            && (r.MaxChildren ?? 0) >= children
                            && (r.Price ?? 0) <= maxPrice)
                .ToListAsync();

            return View("RoomList", rooms);
        }

        [Authorize]
        public async Task<IActionResult> SingleRoom(int id)
        {
            await SetProfileLinkAsync();

            var room = await _context.Rooms
                .Include(r => r.RoomType)
                .Include(r => r.RoomImages)
                .Include(r => r.Reviews)
                    .ThenInclude(rv => rv.CustomerInfo)
                .FirstOrDefaultAsync(r => r.RoomId == id);

            if (room == null) return NotFound();
            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookNow(int roomId, DateOnly checkIn, DateOnly checkOut, int numAdults, int numChildren)
        {
            var room = await _context.Rooms.FindAsync(roomId);
            if (room == null) return NotFound();

            if (checkOut <= checkIn)
            {
                TempData["Error"] = "Check-out phải sau Check-in.";
                return RedirectToAction("SingleRoom", new { id = roomId });
            }

            var days = (checkOut.ToDateTime(TimeOnly.MinValue) - checkIn.ToDateTime(TimeOnly.MinValue)).TotalDays;
            if (days < 1) days = 1;

            var totalPrice = room.Price * (decimal)days;
            var depositAmount = totalPrice * DEPOSIT_PERCENTAGE; // Tính 30% tiền cọc
            var bookingDate = DateTime.Now;
            var depositDeadline = bookingDate.AddHours(DEPOSIT_DEADLINE_HOURS);
            
            // PaymentDeadline: nếu check-in quá gần (< 48h) thì deadline = ngày đặt + 1h, nếu không thì = check-in - 48h
            var checkInDateTime = checkIn.ToDateTime(TimeOnly.MinValue);
            var hoursUntilCheckIn = (checkInDateTime - bookingDate).TotalHours;
            var paymentDeadline = hoursUntilCheckIn > PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN 
                ? checkInDateTime.AddHours(-PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN)
                : bookingDate.AddHours(1); // Nếu đặt quá gần ngày check-in thì phải thanh toán ngay

            var booking = new Booking
            {
                RoomId = roomId,
                Username = CurrentUser,
                CheckIn = checkIn,
                CheckOut = checkOut,
                NumAdults = numAdults,
                NumChildren = numChildren,
                StayDurationHours = (int)(days * 24),
                TotalPrice = totalPrice,
                BookingStatusId = STATUS_PENDING,
                // Deposit & Payment info
                DepositAmount = depositAmount,
                DepositPaid = 0, // Chưa thanh toán
                PaymentDeadline = paymentDeadline,
                // Booking timestamp
                BookingDate = bookingDate
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            TempData["DepositInfo"] = $"Bạn cần thanh toán tiền cọc {depositAmount:N0} VNĐ (30% tổng tiền) trong vòng 24 giờ.";
            return RedirectToAction(nameof(Checkout), new { id = booking.BookingId });
        }

        public async Task<IActionResult> Checkout(int id)
        {
            await SetProfileLinkAsync();

            var booking = await _context.Bookings
                .Include(b => b.Room)
                .ThenInclude(r => r.RoomType)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();
            if (!IsAdmin && booking.Username != CurrentUser) return Forbid();

            return View("Checkout", booking);
        }
    }
}
