using HotelBookingSystem.Data;
using HotelBookingSystem.DTOs;
using HotelBookingSystem.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace HotelBookingSystem.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly HotelDbContext _db;

    public ReviewsController(HotelDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get all reviews with optional filters
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetReviews(
        [FromQuery] int? minRating,
        [FromQuery] int? maxRating)
    {
        var query = _db.Reviews
            .Include(r => r.CustomerInfo)
            .AsQueryable();

        if (minRating.HasValue)
            query = query.Where(r => r.Rating >= minRating.Value);

        if (maxRating.HasValue)
            query = query.Where(r => r.Rating <= maxRating.Value);

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.ReviewId,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.RoomId,
                Customer = new
                {
                    r.CustomerInfo.CustomerInfoId,
                    r.CustomerInfo.FullName,
                    r.CustomerInfo.Email,
                    r.CustomerInfo.Username
                }
            })
            .ToListAsync();

        return Ok(reviews);
    }

    /// <summary>
    /// Get review by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetReview(int id)
    {
        var review = await _db.Reviews
            .Include(r => r.CustomerInfo)
            .Where(r => r.ReviewId == id)
            .Select(r => new
            {
                r.ReviewId,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.RoomId,
                Customer = new
                {
                    r.CustomerInfo.CustomerInfoId,
                    r.CustomerInfo.FullName,
                    r.CustomerInfo.Email,
                    r.CustomerInfo.Username
                }
            })
            .FirstOrDefaultAsync();

        if (review == null)
            return NotFound(new { message = "Review not found" });

        return Ok(review);
    }

    /// Get review by RoomID
    [HttpGet("room/{roomId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetReviewByRoomId(int roomId)
    {
        var review = await _db.Reviews
            .Include (r => r.CustomerInfo)
            .Where (r => r.RoomId == roomId)
            .Select (r => new
            {
                r.ReviewId,
                r.Rating,
                r.Comment,
                r.CreatedAt,
                r.RoomId,
                Customer = new
                {
                    r.CustomerInfo.CustomerInfoId,
                    r.CustomerInfo.FullName,
                    r.CustomerInfo.Email,
                    r.CustomerInfo.Username
                }
            })
            .ToListAsync();
        if (review == null)
            return NotFound(new { message = "Review not found"});
            
        return Ok(review);
    }

    /// <summary>
    /// Create new review (Customer only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme + ",app-cookie", Roles = "Customer")]
    [HttpPost]
    public async Task<ActionResult<Review>> AddReview([FromBody] CreateReviewDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // Get customer info
        var userIdentifier = User.Identity?.Name
                      ?? User.FindFirst("sub")?.Value
                      ?? User.FindFirst("email")?.Value;

        if (string.IsNullOrEmpty(userIdentifier))
            return Unauthorized(new { message = "Token undefined or expired." });

        var customerInfo = await _db.CustomerInfos
        .FirstOrDefaultAsync(c => c.Username == userIdentifier || c.Email == userIdentifier);
        if (customerInfo == null)
        {
            customerInfo = new CustomerInfo
            {
                Username = userIdentifier,
                Email = userIdentifier.Contains("@") ? userIdentifier : null,
                FullName = userIdentifier.Split('@').FirstOrDefault() ?? "Guest"
                // Các field khác để null cũng được
            };
            _db.CustomerInfos.Add(customerInfo);
            await _db.SaveChangesAsync();
        }

        var review = new Review
        {
            RoomId = dto.RoomId,
            CustomerInfoId = customerInfo.CustomerInfoId,
            Rating = dto.Rating,
            Comment = dto.Comment,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetReview), new { id = review.ReviewId }, review);
    }

    /// <summary>
    /// Update review (Owner only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Customer")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateReview(int id, [FromBody] Review review)
    {
        if (id != review.ReviewId)
            return BadRequest(new { message = "ID mismatch" });

        var existingReview = await _db.Reviews
            .Include(r => r.CustomerInfo)
            .FirstOrDefaultAsync(r => r.ReviewId == id);

        if (existingReview == null)
            return NotFound(new { message = "Review not found" });

        // Check ownership
        if (existingReview.CustomerInfo.Username != User.Identity?.Name)
            return Forbid();

        existingReview.Rating = review.Rating;
        existingReview.Comment = review.Comment;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete review (Owner only)
    /// </summary>
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteReview(int id)
    {
        var review = await _db.Reviews
            .Include(r => r.CustomerInfo)
            .FirstOrDefaultAsync(r => r.ReviewId == id);

        if (review == null)
            return NotFound(new { message = "Review not found" });

        // Check authorization
        var isAdmin = User.IsInRole("Admin");
        var isOwner = review.CustomerInfo.Username == User.Identity?.Name;

        if (!isAdmin && !isOwner)
            return Forbid();

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Get review statistics
    /// </summary>
    [HttpGet("statistics")]
    public async Task<ActionResult<object>> GetReviewStatistics()
    {
        var stats = new
        {
            TotalReviews = await _db.Reviews.CountAsync(),
            AverageRating = await _db.Reviews.AverageAsync(r => (double?)r.Rating) ?? 0,
            RatingDistribution = await _db.Reviews
                .GroupBy(r => r.Rating)
                .Select(g => new
                {
                    Rating = g.Key,
                    Count = g.Count()
                })
                .OrderBy(x => x.Rating)
                .ToListAsync()
        };

        return Ok(stats);
    }
}
