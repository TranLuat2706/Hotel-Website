namespace HotelBookingSystem.Services;

/// <summary>
/// Centralized constants for booking and payment logic
/// </summary>
public static class BookingConstants
{
    // Booking Status IDs
    public const int STATUS_PENDING = 1;
    public const int STATUS_CONFIRMED = 2;
    public const int STATUS_CANCELLED = 3;
    public const int STATUS_COMPLETED = 4;

    // Deposit & Payment
    public const decimal DEPOSIT_PERCENTAGE = 0.30m; // 30% deposit required
    public const int DEPOSIT_DEADLINE_HOURS = 24; // Must pay deposit within 24 hours
    public const int PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN = 48; // Full payment 48h before check-in

    // Cancellation Policy - Refund Percentages
    public const int CANCEL_FULL_REFUND_DAYS = 7; // 100% refund if cancelled 7+ days before check-in
    public const int CANCEL_HALF_REFUND_DAYS = 3; // 50% refund if cancelled 3-7 days before check-in
    // < 3 days = No refund

    public static decimal CalculateRefundPercentage(int daysUntilCheckIn)
    {
        if (daysUntilCheckIn >= CANCEL_FULL_REFUND_DAYS)
            return 1.0m; // 100%
        if (daysUntilCheckIn >= CANCEL_HALF_REFUND_DAYS)
            return 0.5m; // 50%
        return 0m; // No refund
    }

    public static string GetRefundMessage(int daysUntilCheckIn)
    {
        if (daysUntilCheckIn >= CANCEL_FULL_REFUND_DAYS)
            return "Hoàn trả 100% tiền cọc (hủy trước 7 ngày).";
        if (daysUntilCheckIn >= CANCEL_HALF_REFUND_DAYS)
            return "Hoàn trả 50% tiền cọc (hủy trước 3-7 ngày).";
        return "Không hoàn tiền cọc (hủy trong vòng 3 ngày).";
    }
}
