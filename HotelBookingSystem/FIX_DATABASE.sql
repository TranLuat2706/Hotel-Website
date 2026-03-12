-- ============================================
-- SCRIPT FIX DATABASE - THÊM DEPOSIT FIELDS
-- Chạy script này trong SQL Server Management Studio
-- ============================================

USE HotelBookingDB;  -- SỬA TÊN DATABASE CHO ĐÚNG
GO

PRINT 'Bắt đầu cập nhật database...';
GO

-- Kiểm tra và thêm các columns mới
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositAmount')
BEGIN
    PRINT 'Thêm column DepositAmount...';
    ALTER TABLE [dbo].[Bookings] ADD [DepositAmount] decimal(10, 2) NULL;
END
ELSE
    PRINT 'Column DepositAmount đã tồn tại.';
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositPaid')
BEGIN
    PRINT 'Thêm column DepositPaid...';
    ALTER TABLE [dbo].[Bookings] ADD [DepositPaid] decimal(10, 2) NULL;
END
ELSE
    PRINT 'Column DepositPaid đã tồn tại.';
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PaymentDeadline')
BEGIN
    PRINT 'Thêm column PaymentDeadline...';
    ALTER TABLE [dbo].[Bookings] ADD [PaymentDeadline] datetime NULL;
END
ELSE
    PRINT 'Column PaymentDeadline đã tồn tại.';
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'BookingDate')
BEGIN
    PRINT 'Thêm column BookingDate...';
    ALTER TABLE [dbo].[Bookings] ADD [BookingDate] datetime NULL;
END
ELSE
    PRINT 'Column BookingDate đã tồn tại.';
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationDate')
BEGIN
    PRINT 'Thêm column CancellationDate...';
    ALTER TABLE [dbo].[Bookings] ADD [CancellationDate] datetime NULL;
END
ELSE
    PRINT 'Column CancellationDate đã tồn tại.';
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationReason')
BEGIN
    PRINT 'Thêm column CancellationReason...';
    ALTER TABLE [dbo].[Bookings] ADD [CancellationReason] nvarchar(500) NULL;
END
ELSE
    PRINT 'Column CancellationReason đã tồn tại.';
GO

-- Update giá trị mặc định cho các booking hiện có
PRINT 'Cập nhật giá trị mặc định cho bookings hiện có...';
UPDATE [dbo].[Bookings]
SET 
    [DepositAmount] = ISNULL([TotalPrice], 0) * 0.30,
    [DepositPaid] = 0,
    [BookingDate] = ISNULL([BookingDate], GETDATE())
WHERE [DepositAmount] IS NULL OR [BookingDate] IS NULL;
GO

-- Hiển thị kết quả
PRINT '';
PRINT '========================================';
PRINT 'CẬP NHẬT DATABASE HOÀN TẤT!';
PRINT '========================================';
PRINT '';
SELECT 
    COUNT(*) as 'Tổng số bookings',
    COUNT(CASE WHEN DepositAmount IS NOT NULL THEN 1 END) as 'Có deposit info'
FROM [dbo].[Bookings];
GO

PRINT '';
PRINT '✅ Bạn có thể chạy project ngay bây giờ!';
PRINT 'Command: dotnet run';
GO
