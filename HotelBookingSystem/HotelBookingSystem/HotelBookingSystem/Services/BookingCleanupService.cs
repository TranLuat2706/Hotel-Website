using HotelBookingSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Services
{
    /// <summary>
    /// Background service to automatically cancel bookings that exceed deposit deadline without payment
    /// </summary>
    public class BookingCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BookingCleanupService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(30); // Check every 30 minutes

        private const int STATUS_PENDING = 1;
        private const int STATUS_CANCELLED = 3;

        public BookingCleanupService(IServiceProvider serviceProvider, ILogger<BookingCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Booking Cleanup Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupExpiredBookings();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while cleaning up expired bookings.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("Booking Cleanup Service stopped.");
        }

        private async Task CleanupExpiredBookings()
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

            var now = DateTime.Now;

            // Find pending bookings where:
            // 1. Status = Pending (1)
            // 2. Deposit not paid (DepositPaid < DepositAmount)
            // 3. Deposit deadline has passed
            var expiredBookings = await context.Bookings
                .Include(b => b.Room)
                .Where(b => b.BookingStatusId == STATUS_PENDING
                    && b.BookingDate.HasValue
                    && b.DepositAmount.HasValue
                    && (b.DepositPaid ?? 0) < b.DepositAmount.Value
                    && b.BookingDate.Value.AddHours(24) < now) // Deposit deadline = booking + 24h
                .ToListAsync();

            if (expiredBookings.Any())
            {
                _logger.LogInformation($"Found {expiredBookings.Count} expired bookings to cancel.");

                foreach (var booking in expiredBookings)
                {
                    booking.BookingStatusId = STATUS_CANCELLED;
                    booking.CancellationDate = DateTime.Now;
                    booking.CancellationReason = "Auto-cancelled: Deposit not paid within 24 hours";

                    // Make room available again
                    if (booking.Room != null)
                    {
                        booking.Room.IsAvailable = true;
                    }

                    _logger.LogInformation($"Auto-cancelled booking #{booking.BookingId} (Deposit deadline: {booking.BookingDate?.AddHours(24):yyyy-MM-dd HH:mm})");
                }

                await context.SaveChangesAsync();
                _logger.LogInformation($"Successfully auto-cancelled {expiredBookings.Count} booking(s).");
            }
        }
    }
}
