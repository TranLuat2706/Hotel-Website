-- MANUAL MIGRATION SCRIPT
-- Run this if automatic migration fails
-- This adds deposit and booking tracking fields to Bookings table

USE HotelBookingDB;  -- TÊN DATABASE ĐÚNG
GO

-- Add new columns to Bookings table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositAmount')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [DepositAmount] decimal(10, 2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'DepositPaid')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [DepositPaid] decimal(10, 2) NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'PaymentDeadline')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [PaymentDeadline] datetime NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'BookingDate')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [BookingDate] datetime NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationDate')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [CancellationDate] datetime NULL;
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Bookings]') AND name = 'CancellationReason')
BEGIN
    ALTER TABLE [dbo].[Bookings]
    ADD [CancellationReason] nvarchar(500) NULL;
END
GO

-- Update existing bookings with default values
UPDATE [dbo].[Bookings]
SET 
    [DepositAmount] = ISNULL([TotalPrice], 0) * 0.30,
    [DepositPaid] = 0,
    [BookingDate] = GETDATE()
WHERE [DepositAmount] IS NULL;
GO

PRINT 'Migration completed successfully!';
GO
