-- ============================================
-- SCRIPT KIỂM TRA CẤU TRÚC DATABASE HIỆN TẠI
-- Chạy script này để xem database có gì
-- ============================================

USE HotelBookingDB;  -- Tên database đúng từ connection string
GO

PRINT '========================================';
PRINT 'KIỂM TRA CẤU TRÚC DATABASE';
PRINT '========================================';
PRINT '';

-- 1. Kiểm tra bảng Bookings có tồn tại không
IF OBJECT_ID(N'[dbo].[Bookings]', 'U') IS NOT NULL
BEGIN
    PRINT '✅ Bảng Bookings đã tồn tại';
    PRINT '';
    
    -- 2. Liệt kê tất cả các columns hiện có
    PRINT 'CÁC COLUMNS HIỆN CÓ TRONG BẢNG BOOKINGS:';
    PRINT '----------------------------------------';
    SELECT 
        COLUMN_NAME as 'Tên Column',
        DATA_TYPE as 'Kiểu dữ liệu',
        IS_NULLABLE as 'Cho phép NULL',
        CHARACTER_MAXIMUM_LENGTH as 'Max Length'
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_NAME = 'Bookings'
    ORDER BY ORDINAL_POSITION;
    
    PRINT '';
    
    -- 3. Kiểm tra các columns mới cần thêm
    PRINT 'KIỂM TRA CÁC COLUMNS MỚI:';
    PRINT '----------------------------------------';
    
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositAmount')
        PRINT '✅ DepositAmount - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ DepositAmount - CHƯA CÓ (cần thêm)';
        
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositPaid')
        PRINT '✅ DepositPaid - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ DepositPaid - CHƯA CÓ (cần thêm)';
        
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PaymentDeadline')
        PRINT '✅ PaymentDeadline - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ PaymentDeadline - CHƯA CÓ (cần thêm)';
        
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'BookingDate')
        PRINT '✅ BookingDate - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ BookingDate - CHƯA CÓ (cần thêm)';
        
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationDate')
        PRINT '✅ CancellationDate - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ CancellationDate - CHƯA CÓ (cần thêm)';
        
    IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationReason')
        PRINT '✅ CancellationReason - ĐÃ TỒN TẠI'
    ELSE
        PRINT '❌ CancellationReason - CHƯA CÓ (cần thêm)';
    
    PRINT '';
    
    -- 4. Đếm số bookings hiện có
    DECLARE @BookingCount INT;
    SELECT @BookingCount = COUNT(*) FROM Bookings;
    PRINT 'TỔNG SỐ BOOKINGS HIỆN TẠI: ' + CAST(@BookingCount AS VARCHAR(10));
    
END
ELSE
BEGIN
    PRINT '❌ Bảng Bookings KHÔNG TỒN TẠI!';
    PRINT 'Cần restore database từ file .bak';
END

PRINT '';
PRINT '========================================';
PRINT 'KIỂM TRA HOÀN TẤT';
PRINT '========================================';
GO

-- Kiểm tra tất cả các bảng trong database
PRINT '';
PRINT 'DANH SÁCH TẤT CẢ CÁC BẢNG:';
PRINT '----------------------------------------';
SELECT 
    TABLE_NAME as 'Tên bảng'
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;
GO
