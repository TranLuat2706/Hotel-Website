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
public class PaymentsController : ControllerBase
{
    private readonly HotelDbContext _db;

    public PaymentsController(HotelDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get all payments (Admin/Receptionist see all, Customer sees own)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetPayments(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? paymentMethod)
    {
        var isAdmin = User.IsInRole("Admin");
        var isReceptionist = User.IsInRole("Receptionist");
        var currentUser = User.Identity?.Name;

        var query = _db.Payments
            .Include(p => p.Booking)
                .ThenInclude(b => b!.UsernameNavigation)
            .Include(p => p.Receptionist)
            .Include(p => p.BillInfos)
            .Where(p => p.Booking != null && p.Booking.UsernameNavigation != null)
            .AsQueryable();

        // Filter by role
        if (!isAdmin && !isReceptionist)
            query = query.Where(p => p.Booking!.Username == currentUser);

        if (fromDate.HasValue)
            query = query.Where(p => p.PaymentDate >= fromDate.Value.ToDateTime(TimeOnly.MinValue));

        if (toDate.HasValue)
            query = query.Where(p => p.PaymentDate <= toDate.Value.ToDateTime(TimeOnly.MaxValue));

        if (!string.IsNullOrEmpty(paymentMethod))
            query = query.Where(p => p.PaymentMethod == paymentMethod);

        var payments = await query
            .OrderByDescending(p => p.PaymentDate)
            .Select(p => new
            {
                p.PaymentId,
                p.Amount,
                p.PaymentMethod,
                p.PaymentDate,
                Booking = new
                {
                    p.Booking!.BookingId,
                    p.Booking.CheckIn,
                    p.Booking.CheckOut,
                    Customer = p.Booking.UsernameNavigation!.Username
                },
                Receptionist = p.Receptionist != null ? new
                {
                    p.Receptionist.FullName
                } : null,
                BillItems = p.BillInfos.Select(b => new
                {
                    b.BillInfoId,
                    b.Description,
                    b.Quantity,
                    b.Price
                })
            })
            .ToListAsync();

        return Ok(payments);
    }

    /// <summary>
    /// Get payment by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetPayment(int id)
    {
        var payment = await _db.Payments
            .Include(p => p.Booking)
                .ThenInclude(b => b!.Room)
            .Include(p => p.Booking)
                .ThenInclude(b => b!.UsernameNavigation)
            .Include(p => p.Receptionist)
            .Include(p => p.BillInfos)
            .Where(p => p.PaymentId == id && p.Booking != null && p.Booking.Room != null && p.Booking.UsernameNavigation != null)
            .Select(p => new
            {
                p.PaymentId,
                p.Amount,
                p.PaymentMethod,
                p.PaymentDate,
                Booking = new
                {
                    p.Booking!.BookingId,
                    p.Booking.CheckIn,
                    p.Booking.CheckOut,
                    p.Booking.TotalPrice,
                    Room = new
                    {
                        p.Booking.Room!.RoomNumber,
                        p.Booking.Room.RoomName
                    },
                    Customer = p.Booking.UsernameNavigation!.Username
                },
                Receptionist = p.Receptionist != null ? new
                {
                    p.Receptionist.ReceptionistId,
                    p.Receptionist.FullName
                } : null,
                BillItems = p.BillInfos.Select(b => new
                {
                    b.BillInfoId,
                    b.Description,
                    b.Quantity,
                    b.Price,
                    Total = b.Quantity * b.Price
                })
            })
            .FirstOrDefaultAsync();

        if (payment == null)
            return NotFound(new { message = "Payment not found" });

        return Ok(payment);
    }

    /// <summary>
    /// Create payment for booking
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Payment>> CreatePayment([FromBody] Payment payment)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var booking = await _db.Bookings
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.BookingId == payment.BookingId);

        if (booking == null)
            return NotFound(new { message = "Booking not found" });

        // Check if already fully paid
        var alreadyPaid = booking.Payments.Sum(p => p.Amount ?? 0);
        var totalPrice = booking.TotalPrice ?? 0;

        if (alreadyPaid >= totalPrice)
            return BadRequest(new { message = "Booking already fully paid" });

        if (payment.Amount + alreadyPaid > totalPrice)
            return BadRequest(new { message = "Payment amount exceeds remaining balance" });

        payment.PaymentDate = DateTime.Now;

        // Set receptionist if user is receptionist
        if (User.IsInRole("Receptionist"))
        {
            var receptionist = await _db.Receptionists
                .FirstOrDefaultAsync(r => r.Username == User.Identity!.Name);
            payment.ReceptionistId = receptionist?.ReceptionistId;
        }

        _db.Payments.Add(payment);

        // Update booking status if fully paid
        if (payment.Amount + alreadyPaid >= totalPrice)
        {
            booking.BookingStatusId = 4; // Completed
        }

        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPayment), new { id = payment.PaymentId }, payment);
    }

    /// <summary>
    /// Get payment summary/statistics (Admin/Receptionist)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin,Receptionist")]
    [HttpGet("summary")]
    public async Task<ActionResult<object>> GetPaymentSummary(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var query = _db.Payments.AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(p => p.PaymentDate >= fromDate.Value.ToDateTime(TimeOnly.MinValue));

        if (toDate.HasValue)
            query = query.Where(p => p.PaymentDate <= toDate.Value.ToDateTime(TimeOnly.MaxValue));

        var summary = new
        {
            TotalPayments = await query.CountAsync(),
            TotalAmount = await query.SumAsync(p => p.Amount ?? 0),
            ByMethod = await query
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new
                {
                    Method = g.Key,
                    Count = g.Count(),
                    Amount = g.Sum(p => p.Amount ?? 0)
                })
                .ToListAsync(),
            Today = new
            {
                Count = await query.Where(p => p.PaymentDate!.Value.Date == DateTime.Today).CountAsync(),
                Amount = await query.Where(p => p.PaymentDate!.Value.Date == DateTime.Today).SumAsync(p => p.Amount ?? 0)
            }
        };

        return Ok(summary);
    }
}
