using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers.API;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class BookingsController : ControllerBase
{
    private readonly HotelDbContext _db;

    // Deposit & Payment Constants (đồng bộ với BookingController)
    private const decimal DEPOSIT_PERCENTAGE = 0.30m; // 30% deposit
    private const int DEPOSIT_DEADLINE_HOURS = 24;
    private const int PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN = 48;

    public BookingsController(HotelDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get all bookings (filtered by role)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetBookings(
        [FromQuery] int? statusId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var currentUser = User.Identity?.Name;
        var isAdmin = User.IsInRole("Admin");
        var isReceptionist = User.IsInRole("Receptionist");

        var query = _db.Bookings
            .Include(b => b.BookingStatus)
            .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
            .Include(b => b.UsernameNavigation)
            .AsQueryable();

        if (!isAdmin && !isReceptionist)
            query = query.Where(b => b.Username == currentUser);

        if (statusId.HasValue)
            query = query.Where(b => b.BookingStatusId == statusId.Value);

        if (fromDate.HasValue)
            query = query.Where(b => b.CheckIn >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(b => b.CheckOut <= toDate.Value);

        var bookings = await query
            .OrderByDescending(b => b.BookingDate ?? DateTime.MinValue)
            .Select(b => new
            {
                b.BookingId,
                b.CheckIn,
                b.CheckOut,
                b.NumAdults,
                b.NumChildren,
                b.TotalPrice,
                b.PaymentMethod,
                // Deposit info
                b.DepositAmount,
                b.DepositPaid,
                b.PaymentDeadline,
                b.BookingDate,
                IsDepositPaid = (b.DepositPaid ?? 0) >= (b.DepositAmount ?? 0),
                Status = b.BookingStatus!.StatusName,
                Room = new
                {
                    b.Room!.RoomId,
                    b.Room.RoomNumber,
                    b.Room.RoomName,
                    b.Room.Price,
                    RoomType = b.Room.RoomType!.RoomTypeName
                },
                Customer = new
                {
                    b.UsernameNavigation!.Username,
                    b.UsernameNavigation.AccountType!.AccountTypeName
                }
            })
            .ToListAsync();

        return Ok(bookings);
    }

    /// <summary>
    /// Get booking by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetBooking(int id)
    {
        var currentUser = User.Identity?.Name;
        var isAdmin = User.IsInRole("Admin");
        var isReceptionist = User.IsInRole("Receptionist");

        var bookingEntity = await _db.Bookings
        .AsNoTracking()
        .FirstOrDefaultAsync(b => b.BookingId == id);

        if (bookingEntity == null)
            return NotFound(new { message = "Booking not found" });

        if (!isAdmin && !isReceptionist && bookingEntity.Username != currentUser)
            return Forbid();

        var booking = await _db.Bookings
            .Include(b => b.BookingStatus)
            .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
            .Include(b => b.UsernameNavigation)
            .Include(b => b.Payments)
            .Include(b => b.Receptionist)
            .Where(b => b.BookingId == id)
            .Select(b => new
            {
                b.BookingId,
                b.CheckIn,
                b.CheckOut,
                b.NumAdults,
                b.NumChildren,
                b.StayDurationHours,
                b.TotalPrice,
                b.PaymentMethod,
                // Deposit & Payment info
                b.DepositAmount,
                b.DepositPaid,
                b.PaymentDeadline,
                b.BookingDate,
                b.CancellationDate,
                b.CancellationReason,
                IsDepositPaid = (b.DepositPaid ?? 0) >= (b.DepositAmount ?? 0),
                RemainingAmount = (b.TotalPrice ?? 0) - (b.DepositPaid ?? 0) - b.Payments.Sum(p => p.Amount ?? 0),
                Status = b.BookingStatus!.StatusName,
                Room = new
                {
                    b.Room!.RoomId,
                    b.Room.RoomNumber,
                    b.Room.RoomName,
                    b.Room.Description,
                    b.Room.Price,
                    RoomType = b.Room.RoomType!.RoomTypeName
                },
                Customer = new
                {
                    b.UsernameNavigation!.Username
                },
                Receptionist = b.Receptionist != null ? new
                {
                    b.Receptionist.ReceptionistId,
                    b.Receptionist.FullName
                } : null,
                Payments = b.Payments.Select(p => new
                {
                    p.PaymentId,
                    p.Amount,
                    p.PaymentMethod,
                    p.PaymentDate
                })
            })
            .FirstOrDefaultAsync();

        return Ok(booking);
    }

    /// <summary>
    /// Create new booking
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Booking>> CreateBooking([FromBody] Booking booking)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        booking.Username = User.Identity?.Name;
        booking.BookingStatusId = 1; // Pending

        var room = await _db.Rooms.FindAsync(booking.RoomId);
        if (room == null || !room.IsAvailable || room.IsUnderMaintenance)
            return BadRequest(new { message = "Room not available" });

        var hasOverlap = await _db.Bookings.AnyAsync(b =>
            b.RoomId == booking.RoomId &&
            b.BookingStatusId != 3 && // Not cancelled
            b.CheckIn < booking.CheckOut &&
            b.CheckOut > booking.CheckIn);

        if (hasOverlap)
            return Conflict(new { message = "Room already booked for selected dates" });

        // Calculate total price and deposit
        if (booking.CheckIn.HasValue && booking.CheckOut.HasValue && room.Price.HasValue)
        {
            var days = (booking.CheckOut.Value.DayNumber - booking.CheckIn.Value.DayNumber);
            if (days < 1) days = 1;
            
            var totalPrice = days * room.Price.Value;
            booking.TotalPrice = totalPrice;
            booking.DepositAmount = totalPrice * DEPOSIT_PERCENTAGE; // 30% deposit
            booking.DepositPaid = 0; // Chưa thanh toán
            
            // Set deadlines
            booking.BookingDate = DateTime.Now;
            booking.PaymentDeadline = booking.CheckIn.Value.ToDateTime(TimeOnly.MinValue)
                .AddHours(-PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN);
        }

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetBooking), new { id = booking.BookingId }, new
        {
            booking.BookingId,
            booking.TotalPrice,
            booking.DepositAmount,
            booking.PaymentDeadline,
            booking.BookingDate,
            Message = $"Booking created. Please pay deposit of {booking.DepositAmount:N0} VND within 24 hours."
        });
    }

    /// <summary>
    /// Update booking status (Admin/Receptionist)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin,Receptionist")]
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateBookingStatus(int id, [FromBody] int statusId)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking == null)
            return NotFound(new { message = "Booking not found" });

        booking.BookingStatusId = statusId;

        if (statusId == 2 && User.IsInRole("Receptionist"))
        {
            var receptionist = await _db.Receptionists
                .FirstOrDefaultAsync(r => r.Username == User.Identity!.Name);
            booking.ReceptionistId = receptionist?.ReceptionistId;
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Cancel booking
    /// </summary>
    [HttpPatch("{id}/cancel")]
    public async Task<IActionResult> CancelBooking(int id, [FromBody] string? cancellationReason = null)
    {
        var booking = await _db.Bookings
            .Include(b => b.Room)
            .FirstOrDefaultAsync(b => b.BookingId == id);
            
        if (booking == null)
            return NotFound(new { message = "Booking not found" });

        var currentUser = User.Identity?.Name;
        var isAdmin = User.IsInRole("Admin");
        
        if (!isAdmin && booking.Username != currentUser)
            return Forbid();

        if (booking.BookingStatusId == 3)
            return BadRequest(new { message = "Booking already cancelled" });

        // Calculate refund
        decimal depositPaid = booking.DepositPaid ?? 0m;
        decimal refundPercentage = 0;
        if (depositPaid > 0 && booking.CheckIn.HasValue)
        {
            var daysUntilCheckIn = (booking.CheckIn.Value.ToDateTime(TimeOnly.MinValue) - DateTime.Today).Days;
            
            if (daysUntilCheckIn >= 7) refundPercentage = 1.0m; // 100%
            else if (daysUntilCheckIn >= 3) refundPercentage = 0.5m; // 50%
            else refundPercentage = 0; // No refund
        }

        decimal refundAmount = depositPaid * refundPercentage;

        booking.BookingStatusId = 3; // Cancelled
        booking.CancellationDate = DateTime.Now;
        booking.CancellationReason = cancellationReason ?? "Cancelled by customer";

        // Make room available
        if (booking.Room != null)
            booking.Room.IsAvailable = true;

        await _db.SaveChangesAsync();

        return Ok(new 
        { 
            message = "Booking cancelled successfully",
            refundPercentage = refundPercentage * 100,
            refundAmount = refundAmount,
            cancellationDate = booking.CancellationDate
        });
    }

    /// <summary>
    /// Delete booking (Admin only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteBooking(int id)
    {
        var booking = await _db.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.BookingId == id);

        if (booking == null)
            return NotFound(new { message = "Booking not found" });

        if (booking.Payments.Any())
            return BadRequest(new { message = "Cannot delete booking with payments" });

        _db.Bookings.Remove(booking);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
