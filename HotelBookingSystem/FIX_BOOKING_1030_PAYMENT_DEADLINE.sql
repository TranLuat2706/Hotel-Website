-- Fix Payment Deadline cho TẤT CẢ bookings
-- Logic: Nếu khoảng cách từ BookingDate đến CheckIn < 48h thì PaymentDeadline = BookingDate + 1h
--        Nếu không thì PaymentDeadline = CheckIn - 48h

USE HotelBookingDB;
GO

-- Kiểm tra tất cả bookings hiện tại
SELECT 
    BookingId,
    BookingDate,
    CheckIn,
    PaymentDeadline,
    DATEDIFF(HOUR, BookingDate, CAST(CheckIn AS DATETIME)) as HoursUntilCheckIn,
    CASE 
        WHEN DATEDIFF(HOUR, BookingDate, CAST(CheckIn AS DATETIME)) > 48 
        THEN DATEADD(HOUR, -48, CAST(CheckIn AS DATETIME))
        ELSE DATEADD(HOUR, 1, BookingDate)
    END as NewPaymentDeadline
FROM Bookings 
WHERE BookingDate IS NOT NULL 
  AND CheckIn IS NOT NULL
ORDER BY BookingId DESC;

-- Update PaymentDeadline cho TẤT CẢ bookings
UPDATE Bookings
SET PaymentDeadline = 
    CASE 
        -- Nếu check-in cách booking > 48h thì deadline = check-in - 48h
        WHEN DATEDIFF(HOUR, BookingDate, CAST(CheckIn AS DATETIME)) > 48 
        THEN DATEADD(HOUR, -48, CAST(CheckIn AS DATETIME))
        -- Nếu check-in quá gần (< 48h) thì deadline = booking + 1h
        ELSE DATEADD(HOUR, 1, BookingDate)
    END
WHERE BookingDate IS NOT NULL 
  AND CheckIn IS NOT NULL;

-- Kiểm tra sau khi update
SELECT 
    BookingId,
    BookingDate,
    CheckIn,
    PaymentDeadline,
    DATEDIFF(HOUR, BookingDate, CAST(CheckIn AS DATETIME)) as HoursUntilCheckIn
FROM Bookings 
WHERE BookingDate IS NOT NULL 
  AND CheckIn IS NOT NULL
ORDER BY BookingId DESC;
