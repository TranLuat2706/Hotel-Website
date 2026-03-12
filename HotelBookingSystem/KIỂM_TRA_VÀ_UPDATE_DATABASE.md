# 🔍 HƯỚNG DẪN KIỂM TRA VÀ UPDATE DATABASE AN TOÀN

## ⚠️ QUAN TRỌNG - ĐỌC KỸ TRƯỚC KHI LÀM

Tôi đã phát hiện:
- ✅ File backup: `HotelBookingDB.bak` (có 2 bản trong project)
- ✅ Tên database thực: `HotelBookingDB` (không phải `HotelBooking`)
- ✅ Đã sửa tất cả scripts cho đúng tên database

---

## 📋 BƯỚC 1: KIỂM TRA DATABASE HIỆN TẠI

### Mở SQL Server Management Studio (SSMS)

1. **Kết nối vào server:**
   - Server: `localhost` hoặc `(local)`
   - Authentication: Windows Authentication
   - Click **Connect**

2. **Chạy script kiểm tra:**
   - File → Open → File...
   - Chọn: `CHECK_DATABASE.sql` (tại Desktop/HotelBookingSystem/)
   - Nhấn **F5** hoặc **Execute**

3. **Xem kết quả:**
   
   Script sẽ hiển thị:
   - ✅ Các columns đã có trong bảng Bookings
   - ❌ Các columns chưa có (cần thêm)
   - Tổng số bookings hiện tại
   - Danh sách tất cả các bảng

### Kịch bản có thể xảy ra:

#### **Kịch bản A: Database đã tồn tại và có dữ liệu**
```
✅ Bảng Bookings đã tồn tại
❌ DepositAmount - CHƯA CÓ (cần thêm)
❌ DepositPaid - CHƯA CÓ (cần thêm)
TỔNG SỐ BOOKINGS: 15
```
→ **Làm BƯỚC 2**

#### **Kịch bản B: Database chưa có hoặc rỗng**
```
❌ Bảng Bookings KHÔNG TỒN TẠI!
```
→ **Làm BƯỚC 2A (Restore từ backup)**

---

## 📋 BƯỚC 2: UPDATE DATABASE

### ✅ Nếu database đã có dữ liệu (Kịch bản A):

**Chạy script update:**
1. File → Open → File...
2. Chọn: `FIX_DATABASE.sql`
3. Nhấn **F5** để Execute

**Script sẽ:**
- Thêm 6 columns mới vào bảng Bookings
- Tự động tính DepositAmount cho bookings cũ (30% của TotalPrice)
- Set DepositPaid = 0 cho tất cả bookings cũ
- Set BookingDate = ngày hiện tại cho bookings cũ

**Kết quả mong đợi:**
```
✅ CẬP NHẬT DATABASE HOÀN TẤT!
Tổng số bookings: 15
Có deposit info: 15
```

---

## 📋 BƯỚC 2A: RESTORE DATABASE TỪ BACKUP (nếu cần)

### Nếu database chưa tồn tại hoặc bị lỗi:

1. **Trong SSMS, chuột phải vào "Databases"**
2. Chọn **Restore Database...**
3. Chọn **Device** → Nhấn **...**
4. **Add** → Tìm file:
   ```
   C:\Users\ADMIN\Desktop\HotelBookingSystem\HotelBookingDB.bak
   ```
5. **Database name**: `HotelBookingDB`
6. Nhấn **OK**

**Sau khi restore xong:**
- Chạy lại `CHECK_DATABASE.sql` để kiểm tra
- Sau đó chạy `FIX_DATABASE.sql` để thêm columns mới

---

## 📋 BƯỚC 3: XÁC NHẬN UPDATE THÀNH CÔNG

### Chạy query kiểm tra:

```sql
USE HotelBookingDB;

-- Kiểm tra schema
SELECT COLUMN_NAME 
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Bookings' 
  AND COLUMN_NAME IN ('DepositAmount', 'DepositPaid', 'BookingDate', 
                      'PaymentDeadline', 'CancellationDate', 'CancellationReason')
ORDER BY COLUMN_NAME;
```

**Kết quả mong đợi:** Thấy đủ 6 columns

### Kiểm tra dữ liệu:

```sql
SELECT TOP 3
    BookingId,
    TotalPrice,
    DepositAmount,
    DepositPaid,
    BookingDate,
    PaymentDeadline
FROM Bookings
ORDER BY BookingId DESC;
```

**Kết quả mong đợi:**
- DepositAmount = TotalPrice * 0.30
- DepositPaid = 0 (cho bookings cũ)
- BookingDate có giá trị

---

## 📋 BƯỚC 4: CHẠY PROJECT

### Sau khi database đã update xong:

```bash
cd C:\Users\ADMIN\Desktop\HotelBookingSystem\HotelBookingSystem\HotelBookingSystem
dotnet run
```

Hoặc nhấn **F5** trong Visual Studio

### Test các chức năng:

1. **Tạo booking mới:**
   - Vào trang chủ → Chọn phòng
   - Book Now → Kiểm tra có hiển thị tiền cọc không

2. **Xem danh sách bookings:**
   - Menu → My Bookings
   - Kiểm tra booking mới nhất có lên đầu không

3. **Hủy booking:**
   - Chọn 1 booking → Cancel
   - Kiểm tra có thông báo refund policy không

---

## 🚨 XỬ LÝ SỰ CỐ

### Lỗi: "Invalid object name 'Bookings'"
→ Database chưa được restore. Làm BƯỚC 2A

### Lỗi: "Column 'DepositAmount' already exists"
→ Đã update rồi, chỉ cần chạy project

### Lỗi: "Cannot open database HotelBookingDB"
→ Kiểm tra SQL Server đã chạy chưa:
```bash
services.msc → Tìm "SQL Server" → Start
```

### Database bị lock/timeout:
1. Đóng tất cả kết nối đến database
2. Trong SSMS: Chuột phải database → Properties → Options
3. Set "Restrict Access" = SINGLE_USER
4. Chạy lại script
5. Set lại = MULTI_USER

---

## 📂 CÁC FILE QUAN TRỌNG

Tất cả trong thư mục: `C:\Users\ADMIN\Desktop\HotelBookingSystem\`

1. **CHECK_DATABASE.sql** - Kiểm tra cấu trúc database
2. **FIX_DATABASE.sql** - Update database thêm columns mới
3. **HotelBookingDB.bak** - File backup database gốc
4. **HƯỚNG_DẪN_HOÀN_TẤT.md** - Hướng dẫn tổng thể
5. **CHỨC_NĂNG_MỚI.md** - Documentation các chức năng

---

## ✅ CHECKLIST

- [ ] Đã mở SQL Server Management Studio
- [ ] Đã chạy CHECK_DATABASE.sql để kiểm tra
- [ ] Đã chạy FIX_DATABASE.sql để update
- [ ] Đã verify bằng query kiểm tra
- [ ] Database có đủ 6 columns mới
- [ ] Đã chạy project thành công
- [ ] Đã test tạo booking mới

---

**Nếu tất cả đều OK → PROJECT HOÀN THÀNH 100%! 🎉**
