using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HotelBookingSystem.Data;
using HotelBookingSystem.Models;

namespace HotelBookingSystem.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly HotelDbContext _context;

        private string? CurrentUser => User?.Identity?.Name;
        private bool IsAdmin => User.IsInRole("Admin");
        private bool IsReceptionist => User.IsInRole("Receptionist");

        private const int STATUS_PENDING = 1;
        private const int STATUS_CONFIRMED = 2;
        private const int STATUS_CANCELLED = 3;
        private const int STATUS_COMPLETED = 4;

        // Deposit & Payment Constants
        private const decimal DEPOSIT_PERCENTAGE = 0.30m; // 30% deposit required
        private const int DEPOSIT_DEADLINE_HOURS = 24;
        private const int PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN = 48;

        private readonly IWebHostEnvironment _env;

        public BookingController(HotelDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            IQueryable<Booking> query = _context.Bookings
                .Include(b => b.BookingStatus)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.Payments);

            if (!IsAdmin && !IsReceptionist && !string.IsNullOrEmpty(CurrentUser))
            {
                query = query.Where(b => b.Username == CurrentUser);
            }

            // Sắp xếp theo thời gian đặt mới nhất lên đầu
            var list = await query.OrderByDescending(b => b.BookingDate ?? DateTime.MinValue).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.BookingStatus)
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.UsernameNavigation)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();
            
            if (IsAdmin)
            {
                ViewBag.Source = "Admin";
            }
            else if (IsReceptionist)
            {
                ViewBag.Source = "Receptionist";
            }
            else
            {
                if (booking.Username != CurrentUser) return Forbid();
                ViewBag.Source = "Customer";
            }
            return View(booking);
        }

        public IActionResult DetailsForCustomer(int id)
        {
            var booking = _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomType)
                .Include(b => b.BookingStatus)
                .FirstOrDefault(b => b.BookingId == id);

            if (booking == null) return NotFound();

            ViewBag.Source = "Customer";
            return View("Details", booking);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int bookingId, string paymentMethod, string actionType)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null) return NotFound();
            if (!IsAdmin && booking.Username != CurrentUser) return Forbid();

            booking.PaymentMethod = paymentMethod;

            if (actionType == "Book")
            {
                // Chỉ đặt chỗ chưa thanh toán
                booking.BookingStatusId = STATUS_PENDING;
                TempData["Success"] = "Booking successful! Please pay deposit within 24 hours.";
            }
            else if (actionType == "Pay")
            {
                // Thanh toán toàn bộ luôn
                var totalAmount = booking.TotalPrice ?? 0m;
                booking.BookingStatusId = STATUS_COMPLETED;
                booking.DepositPaid = booking.DepositAmount ?? 0m; // Đánh dấu đã cọc
                
                booking.Payments.Add(new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = totalAmount,
                    PaymentMethod = paymentMethod
                });
                
                if (booking.Room != null) booking.Room.IsAvailable = true;
                TempData["Success"] = "Full payment successful!";
            }
            else if (actionType == "PayDeposit")
            {
                // Thanh toán tiền cọc 30%
                var depositAmount = booking.DepositAmount ?? 0m;
                booking.DepositPaid = depositAmount;
                booking.BookingStatusId = STATUS_CONFIRMED; // Chuyển sang Confirmed sau khi cọc
                
                booking.Payments.Add(new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = depositAmount,
                    PaymentMethod = paymentMethod
                });
                
                TempData["Success"] = $"Deposit payment successful ({depositAmount:N0} VNĐ). Please pay remaining amount before check-in.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = booking.BookingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(int id, int statusId)
        {
            var booking = _context.Bookings.Find(id);
            if (booking == null) return NotFound();

            booking.BookingStatusId = statusId;
            _context.SaveChanges();

            TempData["Success"] = "Booking status updated successfully.";

            return RedirectToAction("Details", new { id = booking.BookingId });

        }

        public async Task<IActionResult> Edit(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                .Include(b => b.BookingStatus)
                .Include(b => b.UsernameNavigation)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Booking model, List<IFormFile> RoomImages)
        {
            if (id != model.BookingId) return NotFound();

            if (ModelState.IsValid)
            {
                var dbBooking = await _context.Bookings
                    .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                    .Include(b => b.BookingStatus)
                    .Include(b => b.UsernameNavigation)
                    .FirstOrDefaultAsync(b => b.BookingId == id);

                if (dbBooking == null) return NotFound();

                dbBooking.CheckIn = model.CheckIn;
                dbBooking.CheckOut = model.CheckOut;
                dbBooking.NumAdults = model.NumAdults;
                dbBooking.NumChildren = model.NumChildren;
                dbBooking.StayDurationHours = model.StayDurationHours;
                dbBooking.TotalPrice = model.TotalPrice;
                dbBooking.PaymentMethod = model.PaymentMethod;

                if (RoomImages != null && RoomImages.Any() && dbBooking.Room != null)
                {
                    var uploadsFolder = Path.Combine(_env.WebRootPath, "images/rooms");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    foreach (var file in RoomImages)
                    {
                        if (file.Length > 0)
                        {
                            var fileName = Path.GetFileName(file.FileName);
                            var filePath = Path.Combine(uploadsFolder, fileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            dbBooking.Room.RoomImages.Add(new RoomImage
                            {
                                RoomId = dbBooking.RoomId,
                                ImageUrl = fileName
                            });
                        }
                    }
                }

                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = dbBooking.BookingId });
            }

            var bookingWithNav = await _context.Bookings
                .Include(b => b.Room).ThenInclude(r => r.RoomImages)
                .Include(b => b.BookingStatus)
                .Include(b => b.UsernameNavigation)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            return View(bookingWithNav);
        }


        public IActionResult Delete(int id)
        {
            var booking = _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefault(b => b.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound();

            _context.Payments.RemoveRange(booking.Payments);

            _context.Bookings.Remove(booking);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? cancellationReason)
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
                return NotFound();

            if (!IsAdmin && booking.Username != CurrentUser)
                return Forbid();

            if (booking.BookingStatusId == STATUS_CANCELLED)
            {
                TempData["Error"] = "This booking has already been cancelled.";
                return RedirectToAction("Details", new { id = booking.BookingId });
            }

            if (booking.BookingStatusId == STATUS_COMPLETED)
            {
                TempData["Error"] = "Cannot cancel a completed booking.";
                return RedirectToAction("Details", new { id = booking.BookingId });
            }

            // Check if check-in date has passed completely (allow cancel on check-in date before midnight)
            if (booking.CheckIn.HasValue)
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                if (booking.CheckIn.Value < today)
                {
                    TempData["Error"] = "Cannot cancel booking after check-in date has passed.";
                    return RedirectToAction("Details", new { id = booking.BookingId });
                }
            }

            // Calculate refund based on cancellation policy
            decimal refundAmount = 0;
            string refundMessage = "";

            if (booking.CheckIn.HasValue)
            {
                var daysUntilCheckIn = (booking.CheckIn.Value.ToDateTime(TimeOnly.MinValue) - DateTime.Today).Days;
                var depositPaid = booking.DepositPaid ?? 0;

                if (daysUntilCheckIn >= 7)
                {
                    refundAmount = depositPaid; // 100% refund
                    refundMessage = "Hoàn trả 100% tiền cọc (hủy trước 7 ngày).";
                }
                else if (daysUntilCheckIn >= 3)
                {
                    refundAmount = depositPaid * 0.5m; // 50% refund
                    refundMessage = "Hoàn trả 50% tiền cọc (hủy trước 3-7 ngày).";
                }
                else
                {
                    refundAmount = 0; // No refund
                    refundMessage = "Không hoàn tiền cọc (hủy trong vòng 3 ngày).";
                }
            }

            // Update booking status
            booking.BookingStatusId = STATUS_CANCELLED;
            booking.CancellationDate = DateTime.Now;
            booking.CancellationReason = cancellationReason ?? "Khách hàng hủy đặt phòng";

            // Make room available again
            if (booking.Room != null)
            {
                booking.Room.IsAvailable = true;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đặt phòng đã được hủy thành công. {refundMessage}";
            if (refundAmount > 0)
            {
                TempData["RefundAmount"] = refundAmount.ToString("N0");
            }

            return RedirectToAction("Details", new { id = booking.BookingId });
        }

    }
}
