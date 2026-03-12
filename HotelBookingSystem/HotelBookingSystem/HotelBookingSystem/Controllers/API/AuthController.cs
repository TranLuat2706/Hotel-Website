using HotelBookingSystem.Data;
using HotelBookingSystem.DTOs;
using HotelBookingSystem.Models;
using HotelBookingSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly HotelDbContext _db;
    private readonly JwtTokenService _jwtService;

    public AuthController(HotelDbContext db, JwtTokenService jwtService)
    {
        _db = db;
        _jwtService = jwtService;
    }

    /// <summary>
    /// Login endpoint - Returns JWT token
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var account = await _db.Accounts
            .Include(a => a.AccountType)
            .FirstOrDefaultAsync(a => a.Username == request.Username);

        if (account == null || !account.IsActive)
            return Unauthorized(new { message = "Invalid credentials" });

        if (!BCrypt.Net.BCrypt.Verify(request.Password, account.Password))
            return Unauthorized(new { message = "Invalid credentials" });

        var role = account.AccountType?.AccountTypeName ?? "Customer";
        var token = _jwtService.GenerateToken(account.Username, role);

        return Ok(new LoginResponse
        {
            Token = token,
            Username = account.Username,
            Role = role,
            ExpiresAt = DateTime.UtcNow.AddMinutes(480)
        });
    }

    /// <summary>
    /// Register new customer account
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<LoginResponse>> Register([FromBody] RegisterRequest request)
    {
        if (await _db.Accounts.AnyAsync(a => a.Username == request.Username))
            return BadRequest(new { message = "Username already exists" });

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);
        var account = new Account
        {
            Username = request.Username,
            Password = hashedPassword,
            IsActive = true,
            AccountTypeId = 2,
            CreatedAt = DateTime.Now
        };

        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();

        var customerInfo = new CustomerInfo
        {
            Username = request.Username,
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone
        };

        _db.CustomerInfos.Add(customerInfo);
        await _db.SaveChangesAsync();

        var token = _jwtService.GenerateToken(account.Username, "Customer");

        return Ok(new LoginResponse
        {
            Token = token,
            Username = account.Username,
            Role = "Customer",
            ExpiresAt = DateTime.UtcNow.AddMinutes(480)
        });
    }

    /// <summary>
    /// Validate token (for testing)
    /// </summary>
    [HttpPost("validate")]
    public IActionResult ValidateToken([FromBody] string token)
    {
        var principal = _jwtService.ValidateToken(token);
        if (principal == null)
            return Unauthorized(new { message = "Invalid token" });

        return Ok(new
        {
            valid = true,
            username = principal.Identity?.Name,
            role = principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
        });
    }
}
