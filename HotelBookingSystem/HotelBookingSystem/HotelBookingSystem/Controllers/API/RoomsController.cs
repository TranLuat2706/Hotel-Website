using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly HotelDbContext _db;

    public RoomsController(HotelDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get all rooms with filters
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetRooms(
        [FromQuery] int? roomTypeId,
        [FromQuery] bool? isAvailable,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice)
    {
        var query = _db.Rooms
            .Include(r => r.RoomType)
            .Include(r => r.RoomImages)
            .Include(r => r.RoomFacilities)
            .AsQueryable();

        if (roomTypeId.HasValue)
            query = query.Where(r => r.RoomTypeId == roomTypeId.Value);

        if (isAvailable.HasValue)
            query = query.Where(r => r.IsAvailable == isAvailable.Value);

        if (minPrice.HasValue)
            query = query.Where(r => r.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(r => r.Price <= maxPrice.Value);

        var rooms = await query
            .Select(r => new
            {
                r.RoomId,
                r.RoomNumber,
                r.RoomName,
                r.Description,
                r.Price,
                r.MaxAdults,
                r.MaxChildren,
                r.IsAvailable,
                r.IsUnderMaintenance,
                RoomType = new
                {
                    r.RoomType!.RoomTypeId,
                    r.RoomType.RoomTypeName,
                    r.RoomType.Description
                },
                Images = r.RoomImages.Select(img => new
                {
                    img.RoomImageId,
                    img.ImageUrl,
                    img.IsMain
                }),
                Facilities = r.RoomFacilities.Select(f => new
                {
                    f.FacilityId,
                    f.FacilityName
                })
            })
            .ToListAsync();

        return Ok(rooms);
    }

    /// <summary>
    /// Get room by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetRoom(int id)
    {
        var room = await _db.Rooms
            .Include(r => r.RoomType)
            .Include(r => r.RoomImages)
            .Include(r => r.RoomFacilities)
            .Where(r => r.RoomId == id)
            .Select(r => new
            {
                r.RoomId,
                r.RoomNumber,
                r.RoomName,
                r.Description,
                r.Price,
                r.MaxAdults,
                r.MaxChildren,
                r.IsAvailable,
                r.IsUnderMaintenance,
                RoomType = new
                {
                    r.RoomType!.RoomTypeId,
                    r.RoomType.RoomTypeName,
                    r.RoomType.Description,
                    r.RoomType.Amenities
                },
                Images = r.RoomImages.Select(img => new
                {
                    img.RoomImageId,
                    img.ImageUrl,
                    img.IsMain,
                    img.Location
                }),
                Facilities = r.RoomFacilities.Select(f => new
                {
                    f.FacilityId,
                    f.FacilityName
                })
            })
            .FirstOrDefaultAsync();

        if (room == null)
            return NotFound(new { message = "Room not found" });

        return Ok(room);
    }

    /// <summary>
    /// Create new room (Admin only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<Room>> CreateRoom([FromBody] Room room)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        room.Username = User.Identity?.Name;
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetRoom), new { id = room.RoomId }, room);
    }

    /// <summary>
    /// Update room (Admin only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpPut("{id}")]
    public async Task<ActionResult> UpdateRoom(int id, [FromBody] Room room)
    {
        if (id != room.RoomId)
            return BadRequest(new { message = "ID mismatch" });

        if (!await _db.Rooms.AnyAsync(r => r.RoomId == id))
            return NotFound(new { message = "Room not found" });

        _db.Entry(room).State = EntityState.Modified;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Concurrency error" });
        }

        return NoContent();
    }

    /// <summary>
    /// Delete room (Admin only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteRoom(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room == null)
            return NotFound(new { message = "Room not found" });

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Get available rooms for date range
    /// </summary>
    [HttpGet("available")]
    public async Task<ActionResult<IEnumerable<object>>> GetAvailableRooms(
        [FromQuery] DateOnly checkIn,
        [FromQuery] DateOnly checkOut)
    {
        var bookedRoomIds = await _db.Bookings
            .Where(b => b.BookingStatusId != 3 && // Not cancelled
                       ((b.CheckIn <= checkOut && b.CheckOut >= checkIn)))
            .Select(b => b.RoomId)
            .Distinct()
            .ToListAsync();

        var availableRooms = await _db.Rooms
            .Include(r => r.RoomType)
            .Include(r => r.RoomImages)
            .Where(r => r.IsAvailable && 
                       !r.IsUnderMaintenance && 
                       !bookedRoomIds.Contains(r.RoomId))
            .Select(r => new
            {
                r.RoomId,
                r.RoomNumber,
                r.RoomName,
                r.Price,
                r.MaxAdults,
                r.MaxChildren,
                RoomType = r.RoomType!.RoomTypeName,
                MainImage = r.RoomImages.FirstOrDefault(img => img.IsMain == true)!.ImageUrl
            })
            .ToListAsync();

        return Ok(availableRooms);
    }
}
