using HotelBookingSystem.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers.API;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin,Receptionist")]
public class StatisticsController : ControllerBase
{
    private readonly HotelDbContext _db;

    public StatisticsController(HotelDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get revenue statistics by date range
    /// </summary>
    [HttpGet("revenue")]
    public async Task<ActionResult<object>> GetRevenueStatistics(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string groupBy = "day") // day, month, year
    {
        var query = _db.Payments.AsQueryable();

        var from = fromDate ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
        var to = toDate ?? DateOnly.FromDateTime(DateTime.Today);

        query = query.Where(p =>
            p.PaymentDate >= from.ToDateTime(TimeOnly.MinValue) &&
            p.PaymentDate <= to.ToDateTime(TimeOnly.MaxValue));

        object revenueData;

        switch (groupBy.ToLower())
        {
            case "month":
                revenueData = await query
                    .GroupBy(p => new
                    {
                        Year = p.PaymentDate!.Value.Year,
                        Month = p.PaymentDate.Value.Month
                    })
                    .Select(g => new
                    {
                        Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                        g.Key.Year,
                        g.Key.Month,
                        Revenue = g.Sum(p => p.Amount ?? 0),
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Year)
                    .ThenBy(x => x.Month)
                    .ToListAsync();
                break;

            case "year":
                revenueData = await query
                    .GroupBy(p => p.PaymentDate!.Value.Year)
                    .Select(g => new
                    {
                        Period = g.Key.ToString(),
                        Year = g.Key,
                        Revenue = g.Sum(p => p.Amount ?? 0),
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Year)
                    .ToListAsync();
                break;

            default: // day
                revenueData = await query
                    .GroupBy(p => p.PaymentDate!.Value.Date)
                    .Select(g => new
                    {
                        Period = g.Key.ToString("yyyy-MM-dd"),
                        Date = g.Key,
                        Revenue = g.Sum(p => p.Amount ?? 0),
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync();
                break;
        }

        return Ok(new
        {
            From = from,
            To = to,
            GroupBy = groupBy,
            Data = revenueData
        });
    }

    /// <summary>
    /// Get booking statistics
    /// </summary>
    [HttpGet("bookings")]
    public async Task<ActionResult<object>> GetBookingStatistics(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var from = fromDate ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
        var to = toDate ?? DateOnly.FromDateTime(DateTime.Today);

        var bookings = await _db.Bookings
            .Include(b => b.BookingStatus)
            .Where(b => b.CheckIn >= from && b.CheckIn <= to)
            .ToListAsync();

        var byRoomType = await _db.Bookings
            .Include(b => b.Room)
                .ThenInclude(r => r!.RoomType)
            .Where(b => b.CheckIn >= from && b.CheckIn <= to && b.Room != null && b.Room.RoomType != null)
            .ToListAsync();

        var stats = new
        {
            TotalBookings = bookings.Count,
            ByStatus = bookings
                .Where(b => b.BookingStatus != null)
                .GroupBy(b => b.BookingStatus!.StatusName)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count(),
                    TotalRevenue = g.Sum(b => b.TotalPrice ?? 0)
                })
                .ToList(),
            ByRoomType = byRoomType
                .GroupBy(b => b.Room!.RoomType!.RoomTypeName)
                .Select(g => new
                {
                    RoomType = g.Key,
                    Count = g.Count(),
                    TotalRevenue = g.Sum(b => b.TotalPrice ?? 0)
                })
                .ToList(),
            AverageBookingValue = bookings.Any() ? bookings.Average(b => (double?)(b.TotalPrice ?? 0)) ?? 0 : 0
        };

        return Ok(stats);
    }

    /// <summary>
    /// Get occupancy rate statistics
    /// </summary>
    [HttpGet("occupancy")]
    public async Task<ActionResult<object>> GetOccupancyStatistics(
        [FromQuery] DateOnly? date)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);

        var totalRooms = await _db.Rooms.CountAsync();
        var availableRooms = await _db.Rooms.CountAsync(r => r.IsAvailable && !r.IsUnderMaintenance);
        
        var occupiedRooms = await _db.Bookings
            .Where(b =>
                b.BookingStatusId == 2 && // Confirmed
                b.CheckIn <= targetDate &&
                b.CheckOut >= targetDate)
            .Select(b => b.RoomId)
            .Distinct()
            .CountAsync();

        var occupancyRate = totalRooms > 0 ? (occupiedRooms * 100.0 / totalRooms) : 0;

        return Ok(new
        {
            Date = targetDate,
            TotalRooms = totalRooms,
            AvailableRooms = availableRooms,
            OccupiedRooms = occupiedRooms,
            OccupancyRate = Math.Round(occupancyRate, 2),
            UnderMaintenance = totalRooms - availableRooms
        });
    }

    /// <summary>
    /// Get dashboard overview
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<object>> GetDashboard()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

        var dashboard = new
        {
            Today = new
            {
                Date = today,
                Revenue = await _db.Payments
                    .Where(p => p.PaymentDate!.Value.Date == DateTime.Today)
                    .SumAsync(p => p.Amount ?? 0),
                Bookings = await _db.Bookings
                    .CountAsync(b => b.CheckIn == today),
                CheckIns = await _db.Bookings
                    .CountAsync(b => b.CheckIn == today && b.BookingStatusId == 2),
                CheckOuts = await _db.Bookings
                    .CountAsync(b => b.CheckOut == today)
            },
            ThisMonth = new
            {
                Revenue = await _db.Payments
                    .Where(p => p.PaymentDate >= thisMonth.ToDateTime(TimeOnly.MinValue))
                    .SumAsync(p => p.Amount ?? 0),
                Bookings = await _db.Bookings
                    .CountAsync(b => b.CheckIn >= thisMonth)
            },
            Rooms = new
            {
                Total = await _db.Rooms.CountAsync(),
                Available = await _db.Rooms.CountAsync(r => r.IsAvailable && !r.IsUnderMaintenance),
                Occupied = await _db.Bookings
                    .Where(b => b.BookingStatusId == 2 && b.CheckIn <= today && b.CheckOut >= today)
                    .Select(b => b.RoomId)
                    .Distinct()
                    .CountAsync(),
                Maintenance = await _db.Rooms.CountAsync(r => r.IsUnderMaintenance)
            },
            RecentBookings = await _db.Bookings
                .Include(b => b.Room)
                .Include(b => b.BookingStatus)
                .Include(b => b.UsernameNavigation)
                .Where(b => b.Room != null && b.BookingStatus != null && b.UsernameNavigation != null)
                .OrderByDescending(b => b.BookingId)
                .Take(5)
                .Select(b => new
                {
                    b.BookingId,
                    b.CheckIn,
                    b.CheckOut,
                    Room = b.Room!.RoomNumber,
                    Customer = b.UsernameNavigation!.Username,
                    Status = b.BookingStatus!.StatusName
                })
                .ToListAsync()
        };

        return Ok(dashboard);
    }

    /// <summary>
    /// Get customer statistics
    /// </summary>
    [HttpGet("customers")]
    public async Task<ActionResult<object>> GetCustomerStatistics()
    {
        var topCustomers = await _db.Bookings
            .Where(b => b.BookingStatusId != 3 && b.UsernameNavigation != null)
            .Include(b => b.UsernameNavigation)
                .ThenInclude(u => u!.CustomerInfos)
            .ToListAsync();

        var stats = new
        {
            TotalCustomers = await _db.CustomerInfos.CountAsync(),
            ActiveCustomers = await _db.Bookings
                .Where(b => b.BookingStatusId != 3)
                .Select(b => b.Username)
                .Distinct()
                .CountAsync(),
            TopCustomers = topCustomers
                .GroupBy(b => b.Username)
                .Select(g => new
                {
                    Username = g.Key,
                    FullName = g.FirstOrDefault()?.UsernameNavigation?.CustomerInfos?.FirstOrDefault()?.FullName ?? "Unknown",
                    TotalBookings = g.Count(),
                    TotalSpent = g.Sum(b => b.TotalPrice ?? 0)
                })
                .OrderByDescending(x => x.TotalSpent)
                .Take(10)
                .ToList()
        };

        return Ok(stats);
    }
}
