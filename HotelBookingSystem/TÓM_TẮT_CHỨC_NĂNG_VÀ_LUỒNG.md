# TÓM TẮT CHỨC NĂNG VÀ LUỒNG HOẠT ĐỘNG
## Hotel Booking System

---

## 🎯 TỔNG QUAN HỆ THỐNG

**Kiến trúc:** ASP.NET Core 8.0 MVC + RESTful API
**Database:** SQL Server (HotelBookingDB)
**Authentication:** Cookie-based (MVC) + JWT Bearer (API)

---

## 👥 CÁC VAI TRÒ VÀ QUYỀN HẠN

### 1. **Customer (Khách hàng)**
- Xem danh sách phòng, tìm kiếm phòng
- Đặt phòng online
- Thanh toán cọc/toàn bộ tiền
- Xem lịch sử booking của mình
- Hủy booking (nếu chưa confirm hoặc chưa check-in)
- Viết review đánh giá phòng

### 2. **Receptionist (Lễ tân)**
- Xem tất cả bookings
- Check-in khách (khi khách đến)
- Check-out khách (tính tiền phụ phí nếu có)
- Nhận thanh toán trực tiếp
- Xem báo cáo doanh thu

### 3. **Admin (Quản trị viên)**
- Tất cả quyền của Receptionist
- Quản lý phòng (CRUD)
- Quản lý loại phòng (CRUD)
- Quản lý tài khoản users
- Xem tất cả payments
- Xem báo cáo chi tiết

---

## 🔄 LUỒNG HOẠT ĐỘNG CHÍNH

### A. LUỒNG ĐẶT PHÒNG (Customer)

#### **Bước 1: Tìm phòng**
```
Homepage → Browse Rooms → Chọn phòng → View Details
```
- Xem thông tin phòng: giá, tiện nghi, hình ảnh
- Xem reviews từ khách khác
- Chọn ngày Check-in, Check-out
- Nhập số lượng người lớn, trẻ em

#### **Bước 2: Tạo Booking**
```
Click "Book Now" → Hệ thống tính:
- Số ngày ở: (Check-out - Check-in)
- Tổng tiền: Giá phòng × Số ngày
- Tiền cọc (30%): Tổng tiền × 0.30
- Deposit Deadline: Booking Date + 24h
- Full Payment Deadline: 
  + Nếu đặt trước ≥48h: Check-in - 48h
  + Nếu đặt gấp <48h: Booking Date + 1h
```

#### **Bước 3: Checkout Page (Chọn phương thức thanh toán)**
```
3 lựa chọn:

┌─────────────────────────────────────────────────┐
│ 1. Book Only (Đặt chỗ không thanh toán)        │
│    → Status: Pending                            │
│    → Phải thanh toán cọc trong 24h              │
│    → Nếu quá hạn: Tự động hủy                  │
├─────────────────────────────────────────────────┤
│ 2. Pay Deposit 30% (Thanh toán cọc)           │
│    → Thanh toán: 30% tổng tiền                 │
│    → Status: Confirmed                          │
│    → DepositPaid = DepositAmount               │
│    → Còn 70% trả trước check-in 48h            │
├─────────────────────────────────────────────────┤
│ 3. Pay Full (Thanh toán toàn bộ)              │
│    → Thanh toán: 100% tổng tiền                │
│    → Status: Completed                          │
│    → Phòng được đánh dấu Available lại         │
│    → Chỉ cần đến check-in                      │
└─────────────────────────────────────────────────┘
```

#### **Bước 4: Xem Booking Details**
```
My Bookings → View Details → Hiển thị:
- Thông tin booking (Check-in, Check-out, Room, Guests)
- Status (Pending/Confirmed/Completed/Cancelled)
- Deposit (30%): Paid/Not paid yet
- Booking Date (timestamp chính xác)
- Deposit Deadline (24h từ booking)
- Full Payment Deadline (48h trước check-in hoặc 1h nếu gấp)
- Nút "Cancel Booking" (nếu đủ điều kiện)
```

#### **Bước 5: Hủy Booking (Optional)**
```
Điều kiện hiển thị nút Cancel:
✓ Là booking của mình (username khớp)
✓ Status = Pending hoặc Confirmed
✓ Check-in chưa qua (CheckIn >= Today)
✓ Chưa bị cancel trước đó
✓ Không phải Admin

Chính sách hoàn tiền:
┌────────────────────────────────────────┐
│ Hủy ≥7 ngày trước check-in: 100% refund │
│ Hủy 3-7 ngày trước: 50% refund         │
│ Hủy <3 ngày trước: 0% refund (no refund)│
└────────────────────────────────────────┘

Khi hủy:
- Status → Cancelled
- CancellationDate = DateTime.Now
- CancellationReason = "Customer cancelled"
- Room.IsAvailable = true
- Hiển thị số tiền được hoàn (nếu có)
```

---

### B. LUỒNG XỬ LÝ BOOKING (Receptionist/Admin)

#### **Check-in Process**
```
Receptionist Dashboard → Bookings → Find booking

Điều kiện check-in:
✓ Status = Confirmed (đã thanh toán cọc)
✓ CheckIn date = Today
✓ Chưa check-in trước đó

Action:
→ Status: Confirmed → In Progress
→ Ghi nhận receptionist xử lý
```

#### **Check-out Process**
```
Find booking đang In Progress

Kiểm tra thanh toán:
- Total Paid = DepositPaid + Sum(Payments)
- Total Due = TotalPrice - Total Paid

Nếu còn nợ:
→ Thu tiền còn lại
→ Tạo Payment record mới

Khi đủ tiền:
→ Status: In Progress → Completed
→ Room.IsAvailable = true
→ Khách có thể rời khách sạn
```

---

### C. TỰ ĐỘNG HỦY BOOKING (Background Service)

```
BookingCleanupService chạy nền mỗi 30 phút:

Tìm booking:
┌──────────────────────────────────────────┐
│ WHERE:                                    │
│   Status = Pending                        │
│   AND DepositPaid < DepositAmount        │
│   AND BookingDate + 24h < DateTime.Now   │
└──────────────────────────────────────────┘

Action tự động:
→ Status → Cancelled
→ CancellationDate = DateTime.Now
→ CancellationReason = "Auto-cancelled: Deposit not paid within 24 hours"
→ Room.IsAvailable = true
→ Ghi log vào console
```

---

## 💰 LUỒNG THANH TOÁN CHI TIẾT

### Timeline thanh toán:

```
T0: Booking Created (19/12/2025 18:22)
│
├─ DepositAmount = TotalPrice × 30%
├─ DepositPaid = 0
├─ Status = Pending
│
├─ Deposit Deadline = T0 + 24h (20/12/2025 18:22)
│   │
│   ├─ Scenario 1: PAY DEPOSIT (trước deadline)
│   │   → DepositPaid = DepositAmount
│   │   → Status = Confirmed
│   │   → Tạo Payment record (Amount = DepositAmount)
│   │
│   └─ Scenario 2: KHÔNG TRẢ (quá deadline)
│       → Auto-cancel by Background Service
│       → Status = Cancelled
│       → Room.IsAvailable = true
│
├─ Full Payment Deadline:
│   │
│   ├─ Case 1: Đặt trước ≥48h
│   │   → Deadline = CheckIn - 48h (23/12/2025 00:00)
│   │
│   └─ Case 2: Đặt gấp <48h
│       → Deadline = T0 + 1h (19/12/2025 19:22)
│
└─ Check-in Date (25/12/2025)
    │
    ├─ Check payment:
    │   Total Paid = DepositPaid + Sum(Payments)
    │
    ├─ If Total Paid ≥ TotalPrice:
    │   → Allow check-in
    │   → Status = In Progress
    │
    └─ If Total Paid < TotalPrice:
        → Request payment of remaining amount
        → Cannot check-in until fully paid
```

---

## 📊 TRẠNG THÁI BOOKING (BookingStatus)

```
┌──────────────┬────────────────────────────────────────┐
│   Status     │           Mô tả                        │
├──────────────┼────────────────────────────────────────┤
│ 1. Pending   │ Vừa tạo, chưa thanh toán cọc          │
│              │ - Có 24h để thanh toán cọc             │
│              │ - Khách có thể hủy (100% refund nếu ≥7d)│
├──────────────┼────────────────────────────────────────┤
│ 2. Confirmed │ Đã thanh toán cọc 30%                  │
│              │ - Đợi đến ngày check-in                │
│              │ - Phải trả 70% còn lại trước 48h       │
│              │ - Khách có thể hủy (refund theo policy)│
├──────────────┼────────────────────────────────────────┤
│ 3. Cancelled │ Đã bị hủy (tự hủy hoặc auto-cancel)   │
│              │ - Không thể khôi phục                  │
│              │ - Hiển thị lý do hủy                   │
│              │ - Hiển thị số tiền được hoàn           │
├──────────────┼────────────────────────────────────────┤
│ 4. Completed │ Đã thanh toán đủ 100%                  │
│              │ - Đã check-out hoặc thanh toán full    │
│              │ - Không thể hủy                        │
│              │ - Có thể viết review                   │
└──────────────┴────────────────────────────────────────┘
```

---

## 🔍 QUẢN LÝ BOOKING (My Bookings)

### Danh sách hiển thị:
```
┌─────────────────────────────────────────────────────────┐
│ 🔔 Bookings are sorted by Booking Date (newest first)  │
├──────────┬──────┬───────────┬───────────┬──────────────┤
│ Booked At│ Room │ Check-in  │ Status    │ Deposit Paid │
├──────────┼──────┼───────────┼───────────┼──────────────┤
│ 19/12    │ 408  │ 25/12     │ Confirmed │ ✓ Yes        │
│ 18:22:40 │      │           │           │              │
├──────────┼──────┼───────────┼───────────┼──────────────┤
│ 18/12    │ 404  │ 20/12     │ Pending   │ ✗ No         │
│ 14:30:15 │      │           │           │              │
└──────────┴──────┴───────────┴───────────┴──────────────┘
```

**Sắp xếp:** OrderByDescending(b => b.BookingDate)
- Booking mới nhất (vừa đặt) hiển thị đầu tiên
- Dễ theo dõi booking gần đây nhất

---

## 🎁 TÍNH NĂNG BỔ SUNG

### 1. **Reviews & Rating**
```
Sau khi check-out (Status = Completed):
→ Customer có thể viết review
→ Rating 1-5 sao
→ Comment text
→ Hiển thị trên trang Room Details
```

### 2. **Payment History**
```
Xem chi tiết lịch sử thanh toán:
- Ngày thanh toán
- Số tiền
- Phương thức (Cash/Credit Card/Paypal)
- Người thu (Receptionist)
```

### 3. **Dashboard & Reports**
```
Admin/Receptionist Dashboard:
- Tổng doanh thu theo khoảng thời gian
- Số lượng bookings theo status
- Top phòng được đặt nhiều nhất
- Biểu đồ doanh thu theo tháng
```

---

## 🔐 BẢO MẬT & PHÂN QUYỀN

### Authentication Flow:
```
Login → Validate Credentials → Generate Token/Cookie
│
├─ MVC: Cookie-based Authentication
│   → HttpContext.User.Identity
│   → [Authorize] attribute
│
└─ API: JWT Bearer Token
    → Header: Authorization: Bearer <token>
    → Expire: 60 minutes
    → Refresh cần login lại
```

### Authorization Rules:
```
Customer:
- Chỉ xem/sửa booking của mình
- Không xem được booking người khác
- Không thể thay đổi status

Receptionist:
- Xem tất cả bookings
- Check-in/Check-out
- Nhận payments
- Không delete được booking

Admin:
- Full access tất cả chức năng
- Quản lý users, rooms, room types
- Xem tất cả reports
- Delete bookings (nếu cần)
```

---

## 📱 API ENDPOINTS (RESTful)

### Bookings API
```
GET    /api/bookings              - List all bookings (Admin/Receptionist)
GET    /api/bookings/my           - My bookings (Customer)
GET    /api/bookings/{id}         - Booking details
POST   /api/bookings              - Create new booking
PUT    /api/bookings/{id}         - Update booking
DELETE /api/bookings/{id}/cancel  - Cancel booking
```

### Rooms API
```
GET    /api/rooms                 - List all rooms
GET    /api/rooms/{id}            - Room details
POST   /api/rooms                 - Create room (Admin)
PUT    /api/rooms/{id}            - Update room (Admin)
DELETE /api/rooms/{id}            - Delete room (Admin)
```

### Authentication API
```
POST   /api/auth/login            - Login (get JWT token)
POST   /api/auth/register         - Register new account
GET    /api/auth/profile          - Get current user profile
```

---

## 🎨 UI/UX FEATURES

### Responsive Design
- Bootstrap 5 framework
- Mobile-friendly layout
- Smooth animations

### Real-time Feedback
- Success/Error messages with TempData
- Color-coded status badges
- Countdown timers cho deadlines

### User-friendly Navigation
- Breadcrumbs navigation
- Quick links trong dashboard
- Search & filter options

---

## 📈 PERFORMANCE & OPTIMIZATION

### Database Optimization
```
- Include() để load related data (eager loading)
- Indexes trên các foreign keys
- Pagination cho danh sách lớn
```

### Caching Strategy
```
- Static files caching (wwwroot)
- View caching cho trang ít thay đổi
- Memory cache cho room types
```

### Background Jobs
```
- BookingCleanupService (auto-cancel expired bookings)
- Chạy mỗi 30 phút
- Logging chi tiết
```

---

## 🔄 WORKFLOW TỔNG HỢP

```
┌─────────────┐
│   Customer  │
└──────┬──────┘
       │
       ▼
┌─────────────────────────────────────────┐
│  1. Browse Rooms → Select Room          │
│  2. Enter dates → Calculate total price │
│  3. Checkout → Choose payment option:   │
│     - Book Only (Pending)               │
│     - Pay Deposit (Confirmed)           │
│     - Pay Full (Completed)              │
└──────────┬──────────────────────────────┘
           │
           ▼
    ┌──────────────┐
    │  Background  │ ◄─── Auto-cancel nếu quá 24h không trả cọc
    │   Service    │
    └──────┬───────┘
           │
           ▼
┌──────────────────────────────────────────┐
│  Customer Actions:                        │
│  - View booking details                   │
│  - Pay remaining amount (if needed)       │
│  - Cancel booking (if allowed)            │
│  - Write review (after check-out)         │
└──────────┬───────────────────────────────┘
           │
           ▼
┌──────────────────────────────────────────┐
│  Receptionist Actions:                    │
│  - Check-in customer (on check-in date)   │
│  - Receive payments                        │
│  - Check-out customer                      │
│  - Handle additional charges               │
└──────────┬───────────────────────────────┘
           │
           ▼
┌──────────────────────────────────────────┐
│  Admin Actions:                           │
│  - View all reports                        │
│  - Manage rooms & room types               │
│  - Manage user accounts                    │
│  - Monitor system performance              │
└───────────────────────────────────────────┘
```

---

## ✅ KẾT LUẬN

Hệ thống Hotel Booking System cung cấp:

1. **Quy trình đặt phòng hoàn chỉnh** với 3 lựa chọn thanh toán linh hoạt
2. **Quản lý cọc thông minh** với deadline tự động và tính năng auto-cancel
3. **Chính sách hoàn tiền rõ ràng** dựa trên thời gian hủy
4. **Phân quyền chặt chẽ** cho 3 vai trò (Customer, Receptionist, Admin)
5. **API RESTful đầy đủ** cho tích hợp mobile/third-party
6. **Background service** tự động xử lý booking hết hạn
7. **UI/UX thân thiện** với responsive design

**Công nghệ sử dụng:**
- ASP.NET Core 8.0 MVC
- Entity Framework Core (Code First)
- SQL Server
- JWT + Cookie Authentication
- Bootstrap 5
- Swagger/OpenAPI

**Database:** 25+ tables với quan hệ chuẩn hóa
**Security:** Role-based authorization, input validation, CSRF protection
