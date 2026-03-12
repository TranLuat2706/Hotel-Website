# TỔNG QUAN PROJECT
## Hotel Booking System - Complete Documentation

---

## 📋 THÔNG TIN Dự ÁN

**Tên dự án:** Hotel Booking System  
**Ngôn ngữ lập trình:** C# (.NET 8.0)  
**Framework:** ASP.NET Core MVC + Web API  
**Database:** SQL Server (HotelBookingDB)  
**Frontend:** Razor Views + Bootstrap 5  
**API Documentation:** Swagger/OpenAPI  

---

## 🎯 MỤC ĐÍCH DỰ ÁN

Xây dựng hệ thống quản lý đặt phòng khách sạn toàn diện với các tính năng:

1. **Đặt phòng online** cho khách hàng
2. **Quản lý booking** cho receptionist/admin
3. **Thanh toán cọc & thanh toán đầy đủ**
4. **Tự động hủy booking** khi quá hạn không thanh toán
5. **Chính sách hoàn tiền** linh hoạt
6. **RESTful API** cho tích hợp bên thứ 3
7. **Báo cáo doanh thu** và thống kê

---

## 🏗️ KIẾN TRÚC HỆ THỐNG

### Mô hình MVC + API

```
┌─────────────────────────────────────────────────────────┐
│                    Presentation Layer                    │
├─────────────────────────┬───────────────────────────────┤
│   MVC (Razor Views)     │     Web API (JSON)            │
│   - Customer UI          │     - Mobile App              │
│   - Admin Dashboard      │     - Third-party Integration │
│   - Receptionist Panel   │     - Swagger Documentation   │
└─────────────┬───────────┴──────────┬────────────────────┘
              │                      │
              ▼                      ▼
┌─────────────────────────────────────────────────────────┐
│                  Business Logic Layer                    │
│  Controllers:                                            │
│  - HomeController (Public pages)                         │
│  - BookingController (Booking CRUD)                      │
│  - PaymentController (Payment processing)                │
│  - RoomController (Room management)                      │
│  - AccountController (Auth & User management)            │
│  - ReceptionistController (Check-in/Check-out)           │
│  - API/BookingsController (RESTful API)                  │
│                                                           │
│  Services:                                               │
│  - JwtTokenService (JWT generation)                      │
│  - BookingCleanupService (Background auto-cancel)        │
└─────────────┬───────────────────────────────────────────┘
              │
              ▼
┌─────────────────────────────────────────────────────────┐
│                    Data Access Layer                     │
│  - HotelDbContext (EF Core DbContext)                   │
│  - Entity Framework Core (ORM)                           │
│  - Code First Migrations                                 │
└─────────────┬───────────────────────────────────────────┘
              │
              ▼
┌─────────────────────────────────────────────────────────┐
│                      Database Layer                      │
│  SQL Server: HotelBookingDB                             │
│  - 25+ Tables with relationships                         │
│  - Indexes & Constraints                                 │
│  - Stored Procedures (optional)                          │
└─────────────────────────────────────────────────────────┘
```

---

## 📊 DATABASE SCHEMA (Chi tiết)

### Core Tables

#### 1. **Accounts** (Tài khoản người dùng)
```sql
- AccountId (PK, Identity)
- Username (Unique, nvarchar(50))
- PasswordHash (nvarchar(255))
- Email (nvarchar(100))
- FullName (nvarchar(100))
- Phone (nvarchar(20))
- AccountTypeId (FK → AccountTypes)
- CreatedAt (datetime)
- IsActive (bit)
```

#### 2. **AccountTypes** (Vai trò)
```sql
- AccountTypeId (PK)
- TypeName (nvarchar(50))
  → 1: Admin
  → 2: Receptionist
  → 3: Customer
```

#### 3. **CustomerInfos** (Thông tin khách hàng)
```sql
- CustomerInfoId (PK, Identity)
- Username (FK → Accounts)
- FullName (nvarchar(100))
- Email (nvarchar(100))
- Phone (nvarchar(20))
- Address (nvarchar(255))
- DateOfBirth (date)
- Gender (nvarchar(10))
```

#### 4. **Receptionists** (Lễ tân)
```sql
- ReceptionistId (PK, Identity)
- Username (FK → Accounts)
- FullName (nvarchar(100))
- Phone (nvarchar(20))
- HireDate (date)
- Salary (decimal)
```

#### 5. **RoomTypes** (Loại phòng)
```sql
- RoomTypeId (PK, Identity)
- RoomTypeName (nvarchar(50))
  → Standard, Deluxe, Suite, Presidential...
- Description (nvarchar(500))
- BasePrice (decimal)
- MaxOccupancy (int)
- ImageUrl (nvarchar(255))
```

#### 6. **Rooms** (Phòng)
```sql
- RoomId (PK, Identity)
- RoomNumber (nvarchar(10))
- RoomName (nvarchar(100))
- RoomTypeId (FK → RoomTypes)
- Price (decimal)
- IsAvailable (bit)
- Floor (int)
- Description (nvarchar(500))
```

#### 7. **RoomFacilities** (Tiện nghi phòng)
```sql
- FacilityId (PK, Identity)
- RoomId (FK → Rooms)
- FacilityName (nvarchar(100))
  → WiFi, Air Conditioner, TV, Mini Bar...
- Description (nvarchar(255))
```

#### 8. **RoomImages** (Hình ảnh phòng)
```sql
- ImageId (PK, Identity)
- RoomId (FK → Rooms)
- ImageUrl (nvarchar(255))
- IsPrimary (bit)
- UploadedAt (datetime)
```

#### 9. **Bookings** (Đặt phòng) - CORE TABLE
```sql
- BookingId (PK, Identity)
- RoomId (FK → Rooms)
- Username (FK → Accounts)
- CheckIn (date)
- CheckOut (date)
- NumAdults (int)
- NumChildren (int)
- StayDurationHours (int)
- TotalPrice (decimal(10,2))
- BookingStatusId (FK → BookingStatus)
- PaymentMethod (nvarchar(50))
- ReceptionistId (FK → Receptionists)

-- ⭐ TÍNH NĂNG ĐẶT CỌC
- DepositAmount (decimal(10,2))        -- Số tiền cọc (30%)
- DepositPaid (decimal(10,2))          -- Đã thanh toán cọc bao nhiêu
- PaymentDeadline (datetime)            -- Hạn thanh toán toàn bộ

-- ⭐ TRACKING THỜI GIAN
- BookingDate (datetime)                -- Ngày giờ đặt phòng

-- ⭐ HỦY ĐẶT PHÒNG
- CancellationDate (datetime)           -- Ngày giờ hủy
- CancellationReason (nvarchar(500))    -- Lý do hủy
```

**Computed Properties (không lưu DB, tính trong code):**
```csharp
- DepositDeadline = BookingDate + 24h
- IsDepositPaid = (DepositPaid >= DepositAmount)
- RemainingAmount = TotalPrice - DepositPaid - Sum(Payments)
- IsFullyPaid = (RemainingAmount <= 0)
- IsPaymentOverdue = (DateTime.Now > PaymentDeadline && !IsFullyPaid)
- IsDepositOverdue = (DateTime.Now > DepositDeadline && !IsDepositPaid)
```

#### 10. **BookingStatus** (Trạng thái booking)
```sql
- StatusId (PK)
- StatusName (nvarchar(50))
  → 1: Pending (Chờ thanh toán cọc)
  → 2: Confirmed (Đã thanh toán cọc)
  → 3: Cancelled (Đã hủy)
  → 4: Completed (Hoàn thành)
```

#### 11. **Payments** (Lịch sử thanh toán)
```sql
- PaymentId (PK, Identity)
- BookingId (FK → Bookings)
- Amount (decimal(10,2))
- PaymentMethod (nvarchar(50))
  → Cash, Credit Card, Paypal, Bank Transfer
- PaymentDate (datetime)
- ReceptionistId (FK → Receptionists)
- Notes (nvarchar(255))
```

#### 12. **Reviews** (Đánh giá)
```sql
- ReviewId (PK, Identity)
- RoomId (FK → Rooms)
- CustomerInfoId (FK → CustomerInfos)
- Rating (int, 1-5)
- Comment (nvarchar(500))
- ReviewDate (datetime)
```

#### 13. **BillInfos** (Hóa đơn)
```sql
- BillId (PK, Identity)
- BookingId (FK → Bookings)
- TotalAmount (decimal)
- TaxAmount (decimal)
- DiscountAmount (decimal)
- FinalAmount (decimal)
- BillDate (datetime)
- PaymentStatus (nvarchar(50))
```

---

## 🔧 CÔNG NGHỆ SỬ DỤNG

### Backend
```
✓ ASP.NET Core 8.0 MVC
✓ ASP.NET Core Web API
✓ Entity Framework Core 8.0 (Code First)
✓ SQL Server 2019/2022
✓ C# 12.0
✓ LINQ
```

### Authentication & Security
```
✓ Cookie-based Authentication (MVC)
✓ JWT Bearer Authentication (API)
✓ Role-based Authorization
✓ AntiForgeryToken (CSRF Protection)
✓ Password Hashing
```

### Frontend
```
✓ Razor Views (.cshtml)
✓ Bootstrap 5.3
✓ jQuery
✓ Font Awesome Icons
✓ Responsive Design
```

### API Documentation
```
✓ Swagger/OpenAPI 3.0
✓ Swashbuckle.AspNetCore
✓ Interactive API Testing
```

### Background Services
```
✓ IHostedService (Background Tasks)
✓ BookingCleanupService (Auto-cancel bookings)
```

---

## 📂 CẤU TRÚC THƯ MỤC

```
HotelBookingSystem/
├── Controllers/                     # MVC Controllers
│   ├── HomeController.cs           # Trang chủ, đặt phòng
│   ├── AccountController.cs        # Login, Register, Profile
│   ├── BookingController.cs        # CRUD bookings
│   ├── RoomController.cs           # Quản lý phòng
│   ├── RoomTypeController.cs       # Quản lý loại phòng
│   ├── PaymentController.cs        # Thanh toán
│   ├── ReceptionistController.cs   # Check-in/Check-out
│   ├── CustomerController.cs       # Customer profile
│   ├── ReviewController.cs         # Reviews
│   ├── AdminController.cs          # Admin dashboard
│   └── API/                        # RESTful API Controllers
│       ├── BookingsController.cs   # Bookings API
│       ├── RoomsController.cs      # Rooms API
│       └── AuthController.cs       # Authentication API
│
├── Models/                          # Domain Models
│   ├── Account.cs
│   ├── AccountType.cs
│   ├── Booking.cs                  # ⭐ Core model với deposit fields
│   ├── BookingStatus.cs
│   ├── Room.cs
│   ├── RoomType.cs
│   ├── RoomFacility.cs
│   ├── RoomImage.cs
│   ├── Payment.cs
│   ├── Review.cs
│   ├── CustomerInfo.cs
│   ├── Receptionist.cs
│   ├── BillInfo.cs
│   └── ErrorViewModel.cs
│
├── DTOs/                            # Data Transfer Objects
│   ├── LoginRequest.cs
│   ├── LoginResponse.cs
│   ├── RegisterRequest.cs
│   └── CreateReviewDto.cs
│
├── Data/                            # Database Context
│   └── HotelDbContext.cs           # EF Core DbContext
│
├── Services/                        # Business Services
│   ├── JwtTokenService.cs          # JWT generation
│   └── BookingCleanupService.cs    # ⭐ Auto-cancel expired bookings
│
├── Migrations/                      # EF Core Migrations
│   ├── 20250724065341_UpdateAccountModel.cs
│   ├── 20250902142028_AddReceptionistSupport.cs
│   ├── 20250902145708_UpdateDatabaseToNewSchema.cs
│   └── 20251126114935_FixPendingChanges_2025.cs
│
├── Views/                           # Razor Views
│   ├── Home/
│   │   ├── Index.cshtml            # Homepage
│   │   ├── SingleRoom.cshtml       # Room details
│   │   └── Checkout.cshtml         # ⭐ Checkout với 3 options thanh toán
│   ├── Booking/
│   │   ├── Index.cshtml            # My bookings (sorted by date)
│   │   ├── Details.cshtml          # ⭐ Booking details với deposit info
│   │   ├── Edit.cshtml
│   │   └── Delete.cshtml
│   ├── Room/
│   ├── Account/
│   ├── Payment/
│   ├── Receptionist/
│   ├── Admin/
│   └── Shared/
│       ├── _Layout.cshtml          # Customer layout
│       ├── _AdminLayout.cshtml     # Admin layout
│       └── _ViewImports.cshtml
│
├── wwwroot/                         # Static Files
│   ├── css/
│   ├── js/
│   ├── images/
│   └── uploads/                    # User uploaded images
│
├── Properties/
│   └── launchSettings.json         # Dev settings
│
├── appsettings.json                 # Configuration
├── appsettings.Development.json
├── Program.cs                       # ⭐ Entry point + Service registration
└── HotelBookingSystem.csproj       # Project file
```

---

## ⚙️ CẤU HÌNH QUAN TRỌNG

### appsettings.json
```json
{
  "ConnectionStrings": {
    "HotelConn": "Server=.;Database=HotelBookingDB;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyHere123456789",
    "Issuer": "HotelBookingSystem",
    "Audience": "HotelBookingAPI",
    "ExpirationMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Program.cs - Service Registration
```csharp
// Database
builder.Services.AddDbContext<HotelDbContext>(options =>
    options.UseSqlServer(connectionString));

// Services
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddHostedService<BookingCleanupService>(); // ⭐ Background service

// Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => { ... })
    .AddJwtBearer(options => { ... });

// Authorization
builder.Services.AddAuthorization();

// API
builder.Services.AddControllers()
    .AddJsonOptions(options => {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// Swagger
builder.Services.AddSwaggerGen(options => { ... });
```

---

## 🚀 TÍNH NĂNG NỔI BẬT

### 1. ⭐ Hệ Thống Đặt Cọc Thông Minh
```
✓ Tính tự động 30% tiền cọc
✓ Deadline 24h để thanh toán cọc
✓ Full payment deadline: 48h trước check-in
✓ Tự động hủy nếu không trả cọc đúng hạn
✓ Tracking trạng thái thanh toán real-time
```

### 2. ⭐ Chính Sách Hủy & Hoàn Tiền
```
✓ Hủy ≥7 ngày: 100% refund
✓ Hủy 3-7 ngày: 50% refund
✓ Hủy <3 ngày: No refund
✓ Hiển thị rõ ràng số tiền được hoàn
✓ Ghi nhận lý do hủy
```

### 3. ⭐ Background Service Tự Động
```
✓ Chạy mỗi 30 phút
✓ Tự động hủy booking quá hạn
✓ Trả phòng về available
✓ Ghi log chi tiết
```

### 4. ⭐ Dual Authentication
```
✓ Cookie-based cho MVC (Customer UI)
✓ JWT Bearer cho API (Mobile/Third-party)
✓ Role-based authorization
✓ Secure password hashing
```

### 5. ⭐ RESTful API đầy đủ
```
✓ CRUD operations cho tất cả entities
✓ Swagger documentation
✓ JSON response format
✓ Error handling chuẩn
✓ Versioning support
```

### 6. ⭐ Smart Booking Management
```
✓ Sắp xếp theo ngày đặt (newest first)
✓ Filter theo status
✓ Search theo room number
✓ Color-coded status badges
✓ Real-time payment tracking
```

---

## 🎨 UI/UX FEATURES

### Customer Interface
```
✓ Responsive design (Mobile, Tablet, Desktop)
✓ Intuitive booking flow
✓ Clear payment options
✓ Real-time price calculation
✓ Visual feedback (success/error messages)
✓ Countdown timers cho deadlines
```

### Admin Dashboard
```
✓ Overview statistics
✓ Revenue charts
✓ Booking management table
✓ Room availability calendar
✓ User management interface
```

### Receptionist Panel
```
✓ Quick check-in/check-out
✓ Payment processing
✓ Guest information lookup
✓ Room status overview
```

---

## 📈 PERFORMANCE & SCALABILITY

### Database Optimization
```
✓ Eager loading với Include()
✓ Indexes trên foreign keys
✓ Pagination cho large datasets
✓ Query optimization
```

### Caching
```
✓ Static file caching
✓ Memory cache cho room types
✓ Response caching cho API
```

### Async Programming
```
✓ Async/await pattern
✓ Non-blocking I/O operations
✓ Background tasks không block main thread
```

---

## 🔒 BẢO MẬT

### Input Validation
```
✓ Data Annotations
✓ Model State validation
✓ Server-side validation
✓ SQL injection prevention (parameterized queries)
```

### Authentication & Authorization
```
✓ Password hashing (không lưu plain text)
✓ JWT token expiration
✓ Role-based access control
✓ CSRF protection với AntiForgeryToken
```

### Secure Communication
```
✓ HTTPS recommended
✓ Secure cookie settings
✓ XSS prevention
```

---

## 📚 DEPENDENCIES (NuGet Packages)

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.EntityFrameworkCore" Version="8.0.x" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.x" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.x" />
  <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="8.0.x" />
  <PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.x" />
  <PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="7.0.x" />
</ItemGroup>
```

---

## 🧪 TESTING

### Test Scenarios
```
1. Booking Flow:
   - Tạo booking mới
   - Thanh toán cọc
   - Thanh toán full
   - Hủy booking

2. Auto-Cancel:
   - Booking không trả cọc sau 24h
   - Verify status = Cancelled
   - Verify room available

3. Refund Policy:
   - Hủy 10 ngày trước → 100%
   - Hủy 5 ngày trước → 50%
   - Hủy 1 ngày trước → 0%

4. Authorization:
   - Customer không xem được booking người khác
   - Receptionist xem được tất cả
   - Admin full access
```

---

## 🚀 DEPLOYMENT

### Prerequisites
```
✓ Windows Server 2019+
✓ IIS 10+
✓ SQL Server 2019+
✓ .NET 8.0 Runtime
```

### Steps
```
1. Publish project:
   dotnet publish -c Release -o ./publish

2. Tạo database:
   - Restore HotelBookingDB.bak hoặc
   - Run migrations: dotnet ef database update

3. Cấu hình IIS:
   - Tạo Application Pool (.NET CLR Version: No Managed Code)
   - Tạo Website trỏ đến publish folder
   - Set permissions cho wwwroot/uploads

4. Update appsettings.json:
   - Connection string
   - JWT secret key
   - Logging settings
```

---

## 📞 SUPPORT & MAINTENANCE

### Monitoring
```
✓ Application logs (ILogger)
✓ Database performance monitoring
✓ Background service logs
✓ API request/response logging
```

### Backup Strategy
```
✓ Daily database backup
✓ Weekly full backup
✓ User uploaded files backup
✓ Configuration backup
```

---

## 📝 FUTURE ENHANCEMENTS

```
1. Email notifications (booking confirmation, cancellation)
2. SMS notifications cho deadline
3. Payment gateway integration (Stripe, PayPal)
4. Multi-language support
5. Advanced reporting & analytics
6. Mobile app (React Native/Flutter)
7. Real-time chat support
8. Loyalty program & discounts
9. Room availability calendar view
10. Integration với booking.com, Agoda
```

---

## 👥 TEAM & CREDITS

**Developed by:** [Your Name/Team]  
**Date:** December 2025  
**Version:** 1.0.0  
**License:** [Your License]  

---

## 📄 LICENSE

[Specify your license here]

---

**© 2025 Hotel Booking System. All rights reserved.**
