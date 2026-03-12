# TECHNICAL CODE DOCUMENTATION
## Hotel Booking System - Code Structure & Implementation Details

---

## 📂 CODE ORGANIZATION

### Nguyên tắc thiết kế
```
✓ MVC Pattern (Model-View-Controller)
✓ Repository Pattern (implicit via EF Core)
✓ Dependency Injection
✓ Separation of Concerns
✓ DRY (Don't Repeat Yourself)
✓ SOLID Principles
```

---

## 🎯 CORE MODELS

### 1. Booking.cs - Model quan trọng nhất

```csharp
namespace HotelBookingSystem.Models
{
    public partial class Booking
    {
        // ========== PRIMARY KEY ==========
        [Key]
        public int BookingId { get; set; }

        // ========== BOOKING INFO ==========
        public int? RoomId { get; set; }
        
        [StringLength(50)]
        public string? Username { get; set; }
        
        public DateOnly? CheckIn { get; set; }
        public DateOnly? CheckOut { get; set; }
        public int? NumAdults { get; set; }
        public int? NumChildren { get; set; }
        public int? StayDurationHours { get; set; }
        
        [Column(TypeName = "decimal(10, 2)")]
        public decimal? TotalPrice { get; set; }
        
        public int? BookingStatusId { get; set; }
        
        [StringLength(50)]
        public string? PaymentMethod { get; set; }
        
        public int? ReceptionistId { get; set; }

        // ========== ⭐ DEPOSIT & PAYMENT TRACKING ==========
        [Column(TypeName = "decimal(10, 2)")]
        public decimal? DepositAmount { get; set; }      // Tiền cọc (30% tổng tiền)
        
        [Column(TypeName = "decimal(10, 2)")]
        public decimal? DepositPaid { get; set; }        // Đã thanh toán cọc bao nhiêu
        
        [Column(TypeName = "datetime")]
        public DateTime? PaymentDeadline { get; set; }   // Hạn thanh toán toàn bộ

        // ========== ⭐ BOOKING TIMESTAMP ==========
        [Column(TypeName = "datetime")]
        public DateTime? BookingDate { get; set; }       // Ngày giờ đặt phòng

        // ========== ⭐ CANCELLATION INFO ==========
        [Column(TypeName = "datetime")]
        public DateTime? CancellationDate { get; set; }  // Ngày giờ hủy
        
        [StringLength(500)]
        public string? CancellationReason { get; set; }  // Lý do hủy

        // ========== NAVIGATION PROPERTIES ==========
        [ForeignKey("BookingStatusId")]
        public virtual BookingStatus? BookingStatus { get; set; }
        
        [ForeignKey("RoomId")]
        public virtual Room? Room { get; set; }
        
        [ForeignKey("Username")]
        public virtual Account? UsernameNavigation { get; set; }
        
        [ForeignKey("ReceptionistId")]
        public virtual Receptionist? Receptionist { get; set; }
        
        public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

        // ========== ⭐ COMPUTED PROPERTIES (Không lưu DB) ==========
        
        /// <summary>
        /// Deadline để thanh toán tiền cọc (24h từ lúc đặt)
        /// </summary>
        [NotMapped]
        public DateTime? DepositDeadline => BookingDate?.AddHours(24);

        /// <summary>
        /// Kiểm tra đã thanh toán đủ tiền cọc chưa
        /// </summary>
        [NotMapped]
        public bool IsDepositPaid => (DepositPaid ?? 0) >= (DepositAmount ?? 0) 
                                      && (DepositAmount ?? 0) > 0;

        /// <summary>
        /// Số tiền còn phải trả (Total - Deposit - Payments)
        /// </summary>
        [NotMapped]
        public decimal RemainingAmount => 
            (TotalPrice ?? 0) - (DepositPaid ?? 0) - Payments.Sum(p => p.Amount ?? 0);

        /// <summary>
        /// Kiểm tra đã thanh toán đủ toàn bộ chưa
        /// </summary>
        [NotMapped]
        public bool IsFullyPaid => RemainingAmount <= 0;

        /// <summary>
        /// Kiểm tra đã quá hạn thanh toán chưa
        /// </summary>
        [NotMapped]
        public bool IsPaymentOverdue => 
            PaymentDeadline.HasValue 
            && DateTime.Now > PaymentDeadline.Value 
            && !IsFullyPaid;

        /// <summary>
        /// Kiểm tra đã quá hạn thanh toán cọc chưa
        /// </summary>
        [NotMapped]
        public bool IsDepositOverdue => 
            DepositDeadline.HasValue 
            && DateTime.Now > DepositDeadline.Value 
            && !IsDepositPaid;
    }
}
```

**Giải thích chi tiết:**

1. **Deposit Fields:**
   - `DepositAmount`: Tính khi tạo booking = TotalPrice × 30%
   - `DepositPaid`: Bắt đầu = 0, cập nhật khi khách thanh toán cọc
   - `PaymentDeadline`: Tính khi tạo booking, có 2 trường hợp

2. **Booking Timestamp:**
   - `BookingDate`: DateTime.Now khi tạo booking
   - Dùng để tính DepositDeadline (24h)
   - Dùng để sắp xếp bookings (newest first)

3. **Cancellation Tracking:**
   - `CancellationDate`: Ghi nhận thời điểm hủy
   - `CancellationReason`: Lý do hủy (từ customer hoặc auto-cancel)

4. **Computed Properties:**
   - `[NotMapped]`: Không tạo column trong DB
   - Tính toán real-time khi access property
   - Giúp UI hiển thị trạng thái động

---

## 🎮 CONTROLLERS

### 1. BookingController.cs - Core Logic

#### Action: ConfirmBooking - Xử lý 3 options thanh toán

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> ConfirmBooking(
    int bookingId, 
    string paymentMethod, 
    string actionType)
{
    var booking = await _context.Bookings
        .Include(b => b.Room)
        .Include(b => b.Payments)
        .FirstOrDefaultAsync(b => b.BookingId == bookingId);

    if (booking == null) return NotFound();
    if (!IsAdmin && booking.Username != CurrentUser) return Forbid();

    booking.PaymentMethod = paymentMethod;

    // ========== OPTION 1: BOOK ONLY ==========
    if (actionType == "Book")
    {
        // Chỉ đặt chỗ, chưa thanh toán gì
        booking.BookingStatusId = STATUS_PENDING;
        TempData["Success"] = "Booking successful! Please pay deposit within 24 hours.";
    }
    // ========== OPTION 2: PAY FULL ==========
    else if (actionType == "Pay")
    {
        // Thanh toán toàn bộ 100%
        var totalAmount = booking.TotalPrice ?? 0m;
        booking.BookingStatusId = STATUS_COMPLETED;
        
        // ⭐ Đánh dấu đã thanh toán cọc
        booking.DepositPaid = booking.DepositAmount ?? 0m;
        
        // Tạo payment record
        booking.Payments.Add(new Payment
        {
            BookingId = booking.BookingId,
            Amount = totalAmount,
            PaymentMethod = paymentMethod
        });
        
        // Trả phòng về available
        if (booking.Room != null) 
            booking.Room.IsAvailable = true;
            
        TempData["Success"] = "Full payment successful!";
    }
    // ========== ⭐ OPTION 3: PAY DEPOSIT (MỚI) ==========
    else if (actionType == "PayDeposit")
    {
        // Thanh toán cọc 30%
        var depositAmount = booking.DepositAmount ?? 0m;
        
        // ⭐ Cập nhật DepositPaid
        booking.DepositPaid = depositAmount;
        
        // ⭐ Chuyển status sang Confirmed
        booking.BookingStatusId = STATUS_CONFIRMED;
        
        // Tạo payment record cho tiền cọc
        booking.Payments.Add(new Payment
        {
            BookingId = booking.BookingId,
            Amount = depositAmount,
            PaymentMethod = paymentMethod
        });
        
        TempData["Success"] = $"Deposit payment successful ({depositAmount:N0} VNĐ). " +
                             "Please pay remaining amount before check-in.";
    }

    await _context.SaveChangesAsync();
    return RedirectToAction("Details", new { id = booking.BookingId });
}
```

**Giải thích flow:**
1. Load booking với related data (Room, Payments)
2. Check authorization (chỉ owner hoặc admin)
3. Xử lý theo actionType:
   - `Book`: Pending, chưa thanh toán → có 24h để trả cọc
   - `PayDeposit`: Confirmed, trả 30% → còn 70% trả sau
   - `Pay`: Completed, trả 100% → done
4. Tạo Payment record trong bảng Payments
5. Cập nhật DepositPaid để tracking
6. Save changes và redirect

---

#### Action: Cancel - Xử lý hủy booking với refund policy

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Cancel(int id, string? cancellationReason)
{
    var booking = await _context.Bookings
        .Include(b => b.Room)
        .Include(b => b.Payments)
        .FirstOrDefaultAsync(b => b.BookingId == id);

    if (booking == null) return NotFound();
    if (!IsAdmin && booking.Username != CurrentUser) return Forbid();

    // ========== VALIDATION ==========
    if (booking.BookingStatusId == STATUS_CANCELLED)
    {
        TempData["Error"] = "This booking has already been cancelled.";
        return RedirectToAction("Details", new { id = booking.BookingId });
    }

    if (booking.BookingStatusId == STATUS_COMPLETED)
    {
        TempData["Error"] = "Cannot cancel a completed booking.";
        return RedirectToAction("Details", new { id = booking.BookingId });
    }

    // ⭐ Check ngày check-in (chỉ block nếu ĐÃ QUA check-in)
    if (booking.CheckIn.HasValue)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (booking.CheckIn.Value < today)
        {
            TempData["Error"] = "Cannot cancel booking after check-in date has passed.";
            return RedirectToAction("Details", new { id = booking.BookingId });
        }
    }

    // ========== ⭐ CALCULATE REFUND BASED ON POLICY ==========
    decimal refundAmount = 0;
    string refundMessage = "";

    if (booking.CheckIn.HasValue)
    {
        // Tính số ngày từ hôm nay đến check-in
        var daysUntilCheckIn = (booking.CheckIn.Value.ToDateTime(TimeOnly.MinValue) 
                                - DateTime.Today).Days;
        
        var depositPaid = booking.DepositPaid ?? 0;

        if (daysUntilCheckIn >= 7)
        {
            // ⭐ Hủy trước 7 ngày → 100% refund
            refundAmount = depositPaid;
            refundMessage = "Hoàn trả 100% tiền cọc (hủy trước 7 ngày).";
        }
        else if (daysUntilCheckIn >= 3)
        {
            // ⭐ Hủy 3-7 ngày trước → 50% refund
            refundAmount = depositPaid * 0.5m;
            refundMessage = "Hoàn trả 50% tiền cọc (hủy trước 3-7 ngày).";
        }
        else
        {
            // ⭐ Hủy < 3 ngày → No refund
            refundAmount = 0;
            refundMessage = "Không hoàn tiền cọc (hủy trong vòng 3 ngày).";
        }
    }

    // ========== UPDATE BOOKING STATUS ==========
    booking.BookingStatusId = STATUS_CANCELLED;
    booking.CancellationDate = DateTime.Now;
    booking.CancellationReason = cancellationReason ?? "Khách hàng hủy đặt phòng";

    // ⭐ Trả phòng về available
    if (booking.Room != null)
    {
        booking.Room.IsAvailable = true;
    }

    await _context.SaveChangesAsync();

    // ========== DISPLAY SUCCESS MESSAGE WITH REFUND INFO ==========
    TempData["Success"] = $"Đặt phòng đã được hủy thành công. {refundMessage}";
    if (refundAmount > 0)
    {
        TempData["RefundAmount"] = refundAmount.ToString("N0");
    }

    return RedirectToAction("Details", new { id = booking.BookingId });
}
```

**Logic refund:**
```
Check-in trong 10 ngày → daysUntilCheckIn = 10
→ >= 7 → refund 100%

Check-in trong 5 ngày → daysUntilCheckIn = 5
→ >= 3 && < 7 → refund 50%

Check-in trong 1 ngày → daysUntilCheckIn = 1
→ < 3 → refund 0%
```

---

### 2. HomeController.cs - Đặt phòng từ public

#### Action: BookNow - Tính toán deposit & deadline

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> BookNow(
    int roomId, 
    DateOnly checkIn, 
    DateOnly checkOut, 
    int numAdults, 
    int numChildren)
{
    var room = await _context.Rooms.FindAsync(roomId);
    if (room == null) return NotFound();

    // Validate dates
    if (checkOut <= checkIn)
    {
        TempData["Error"] = "Check-out phải sau Check-in.";
        return RedirectToAction("SingleRoom", new { id = roomId });
    }

    // ========== CALCULATE BOOKING DETAILS ==========
    var days = (checkOut.ToDateTime(TimeOnly.MinValue) 
                - checkIn.ToDateTime(TimeOnly.MinValue)).TotalDays;
    if (days < 1) days = 1;

    var totalPrice = room.Price * (decimal)days;
    
    // ⭐ Tính tiền cọc 30%
    var depositAmount = totalPrice * DEPOSIT_PERCENTAGE; // 0.30m
    
    var bookingDate = DateTime.Now;
    
    // ⭐ Deposit deadline = 24h từ lúc đặt
    var depositDeadline = bookingDate.AddHours(DEPOSIT_DEADLINE_HOURS); // 24
    
    // ⭐ Payment deadline: Phức tạp hơn
    // Case 1: Đặt trước ≥48h → Deadline = Check-in - 48h
    // Case 2: Đặt gấp <48h → Deadline = Booking + 1h (phải trả ngay)
    var checkInDateTime = checkIn.ToDateTime(TimeOnly.MinValue);
    var hoursUntilCheckIn = (checkInDateTime - bookingDate).TotalHours;
    
    var paymentDeadline = hoursUntilCheckIn > PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN 
        ? checkInDateTime.AddHours(-PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN) // 48h trước
        : bookingDate.AddHours(1); // Đặt gấp → 1h

    // ========== CREATE BOOKING ==========
    var booking = new Booking
    {
        RoomId = roomId,
        Username = CurrentUser,
        CheckIn = checkIn,
        CheckOut = checkOut,
        NumAdults = numAdults,
        NumChildren = numChildren,
        StayDurationHours = (int)(days * 24),
        TotalPrice = totalPrice,
        BookingStatusId = STATUS_PENDING,
        
        // ⭐ Deposit & Payment info
        DepositAmount = depositAmount,
        DepositPaid = 0, // Chưa thanh toán
        PaymentDeadline = paymentDeadline,
        
        // ⭐ Booking timestamp
        BookingDate = bookingDate
    };

    _context.Bookings.Add(booking);
    await _context.SaveChangesAsync();

    TempData["DepositInfo"] = $"Bạn cần thanh toán tiền cọc {depositAmount:N0} VNĐ " +
                               "(30% tổng tiền) trong vòng 24 giờ.";
    
    return RedirectToAction(nameof(Checkout), new { id = booking.BookingId });
}
```

**Payment Deadline Logic:**
```csharp
Ví dụ 1: Đặt trước
- BookingDate: 15/12/2025 10:00
- CheckIn: 25/12/2025 00:00
- hoursUntilCheckIn = 240h = 10 ngày
- 240 > 48 → TRUE
- PaymentDeadline = 25/12 - 48h = 23/12/2025 00:00

Ví dụ 2: Đặt gấp
- BookingDate: 19/12/2025 18:22
- CheckIn: 19/12/2025 00:00
- hoursUntilCheckIn = -18.37h (âm!)
- -18.37 > 48 → FALSE
- PaymentDeadline = 19/12 18:22 + 1h = 19/12/2025 19:22
```

---

## 🤖 BACKGROUND SERVICE

### BookingCleanupService.cs - Auto-cancel expired bookings

```csharp
namespace HotelBookingSystem.Services
{
    /// <summary>
    /// Background service chạy định kỳ để tự động hủy bookings
    /// không thanh toán cọc đúng hạn
    /// </summary>
    public class BookingCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BookingCleanupService> _logger;
        
        // ⭐ Check mỗi 30 phút
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(30);

        private const int STATUS_PENDING = 1;
        private const int STATUS_CANCELLED = 3;

        public BookingCleanupService(
            IServiceProvider serviceProvider, 
            ILogger<BookingCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        /// <summary>
        /// Entry point của background service
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Booking Cleanup Service started.");

            // ⭐ Chạy vô hạn cho đến khi app shutdown
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupExpiredBookings();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, 
                        "Error occurred while cleaning up expired bookings.");
                }

                // ⭐ Đợi 30 phút rồi check lại
                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("Booking Cleanup Service stopped.");
        }

        /// <summary>
        /// Logic tìm và hủy bookings hết hạn
        /// </summary>
        private async Task CleanupExpiredBookings()
        {
            // ⭐ Tạo scope mới cho DI (vì service này là Singleton)
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

            var now = DateTime.Now;

            // ========== QUERY EXPIRED BOOKINGS ==========
            var expiredBookings = await context.Bookings
                .Include(b => b.Room)
                .Where(b => 
                    b.BookingStatusId == STATUS_PENDING                      // Status = Pending
                    && b.BookingDate.HasValue                                 // Có booking date
                    && b.DepositAmount.HasValue                               // Có deposit amount
                    && (b.DepositPaid ?? 0) < b.DepositAmount.Value          // Chưa trả đủ cọc
                    && b.BookingDate.Value.AddHours(24) < now)               // Quá 24h
                .ToListAsync();

            if (expiredBookings.Any())
            {
                _logger.LogInformation(
                    $"Found {expiredBookings.Count} expired bookings to cancel.");

                foreach (var booking in expiredBookings)
                {
                    // ⭐ Hủy booking
                    booking.BookingStatusId = STATUS_CANCELLED;
                    booking.CancellationDate = DateTime.Now;
                    booking.CancellationReason = 
                        "Auto-cancelled: Deposit not paid within 24 hours";

                    // ⭐ Trả phòng về available
                    if (booking.Room != null)
                    {
                        booking.Room.IsAvailable = true;
                    }

                    _logger.LogInformation(
                        $"Auto-cancelled booking #{booking.BookingId} " +
                        $"(Deposit deadline: {booking.BookingDate?.AddHours(24):yyyy-MM-dd HH:mm})");
                }

                await context.SaveChangesAsync();
                
                _logger.LogInformation(
                    $"Successfully auto-cancelled {expiredBookings.Count} booking(s).");
            }
        }
    }
}
```

**Registration trong Program.cs:**
```csharp
// ⭐ Register background service
builder.Services.AddHostedService<BookingCleanupService>();
```

**Giải thích:**
- `BackgroundService`: Base class từ .NET, chạy nền độc lập
- `ExecuteAsync`: Main loop, chạy liên tục
- `CreateScope`: Tạo scope mới vì service singleton không thể inject scoped services trực tiếp
- `_checkInterval`: 30 phút để không quá tải DB
- Logging chi tiết để monitor

---

## 🎨 VIEWS

### Details.cshtml - Hiển thị booking với deposit info

```cshtml
@model HotelBookingSystem.Models.Booking

@{
    ViewData["Title"] = "Booking Details";
    bool isAdmin = User.IsInRole("Admin");
    string? me = User.Identity?.Name;
    DateOnly today = DateOnly.FromDateTime(DateTime.Today);

    // ⭐ Điều kiện hiển thị nút Cancel
    bool canCancel = !isAdmin
        && string.Equals(Model.Username, me, StringComparison.OrdinalIgnoreCase)
        && (Model.BookingStatusId == 1 || Model.BookingStatusId == 2)  // Pending hoặc Confirmed
        && Model.CheckIn.HasValue
        && Model.CheckIn.Value >= today
        && !Model.CancellationDate.HasValue;
}

<!-- ========== DEPOSIT SECTION ========== -->
@if (Model.DepositAmount.HasValue && Model.DepositAmount.Value > 0)
{
    <dt class="col-sm-3 text-warning">⭐ Deposit (30%)</dt>
    <dd class="col-sm-9">
        <span class="badge bg-warning text-dark">
            @Model.DepositAmount?.ToString("N0") VNĐ
        </span>
        
        @* ⭐ Check deposit paid status *@
        @if (Model.DepositPaid.HasValue && Model.DepositPaid.Value > 0)
        {
            <span class="text-success ms-2">
                ✓ Paid: @Model.DepositPaid?.ToString("N0") VNĐ
            </span>
        }
        else
        {
            <span class="text-danger ms-2">✗ Not paid yet</span>
        }
    </dd>

    <dt class="col-sm-3">📅 Booking Date</dt>
    <dd class="col-sm-9">@Model.BookingDate?.ToString("dd/MM/yyyy HH:mm:ss")</dd>

    @* ⭐ Deposit Deadline (computed) *@
    @if (Model.DepositDeadline.HasValue)
    {
        <dt class="col-sm-3">⏰ Deposit Deadline</dt>
        <dd class="col-sm-9">
            <span class="@(Model.IsDepositOverdue ? "text-danger" : "text-warning")">
                @Model.DepositDeadline?.ToString("dd/MM/yyyy HH:mm")
            </span>
            <small class="text-muted">(24 hours from booking)</small>
        </dd>
    }

    @* ⭐ Full Payment Deadline (tính động) *@
    @if (Model.PaymentDeadline.HasValue || 
         (Model.BookingDate.HasValue && Model.CheckIn.HasValue))
    {
        DateTime? calculatedDeadline = null;
        
        @* Tính lại deadline trong view để luôn đúng *@
        if (Model.BookingDate.HasValue && Model.CheckIn.HasValue)
        {
            var checkInDateTime = Model.CheckIn.Value.ToDateTime(TimeOnly.MinValue);
            var hoursUntilCheckIn = (checkInDateTime - Model.BookingDate.Value).TotalHours;
            
            calculatedDeadline = hoursUntilCheckIn > 48 
                ? checkInDateTime.AddHours(-48)
                : Model.BookingDate.Value.AddHours(1);
        }
        
        var displayDeadline = calculatedDeadline ?? Model.PaymentDeadline;
        
        <dt class="col-sm-3">💳 Full Payment Deadline</dt>
        <dd class="col-sm-9">
            <span class="text-info">@displayDeadline?.ToString("dd/MM/yyyy HH:mm")</span>
            <small class="text-muted">
                (48 hours before check-in or 1 hour if booking too close)
            </small>
        </dd>
    }
}

@* ========== CANCELLATION INFO ========== *@
@if (Model.CancellationDate.HasValue)
{
    <dt class="col-sm-3 text-danger">❌ Cancelled On</dt>
    <dd class="col-sm-9 text-danger">
        @Model.CancellationDate?.ToString("dd/MM/yyyy HH:mm:ss")
    </dd>

    @if (!string.IsNullOrEmpty(Model.CancellationReason))
    {
        <dt class="col-sm-3">Reason</dt>
        <dd class="col-sm-9">@Model.CancellationReason</dd>
    }
}

<!-- ========== CANCEL BUTTON ========== -->
@if (canCancel)
{
    <form asp-controller="Booking" asp-action="Cancel" method="post" class="d-inline">
        @Html.AntiForgeryToken()
        <input type="hidden" name="id" value="@Model.BookingId" />
        <input type="hidden" name="cancellationReason" value="Customer cancelled" />
        
        <button type="submit" class="btn btn-outline-danger ms-2" 
                onclick="return confirm('Are you sure you want to cancel this booking?')">
            Cancel Booking
        </button>
    </form>
}
```

**Giải thích logic view:**
1. **canCancel**: Computed property để quyết định hiển thị nút Cancel
2. **Deposit Status**: Check `DepositPaid > 0` để hiển thị ✓ hoặc ✗
3. **Calculated Deadline**: Tính lại trong view để đảm bảo accuracy
4. **Color coding**: Warning, Danger, Success theo trạng thái
5. **Inline confirm**: JavaScript confirm trước khi submit form

---

### Checkout.cshtml - 3 payment options

```cshtml
<form asp-action="ConfirmBooking" asp-controller="Booking" method="post" class="mt-4">
    <input type="hidden" name="bookingId" value="@Model.BookingId" />

    <div class="form-group mb-3">
        <label>💳 Payment Method</label>
        <select name="paymentMethod" class="form-select">
            <option value="Cash">💵 Cash</option>
            <option value="Credit Card">💳 Credit Card</option>
            <option value="Paypal">🅿️ Paypal</option>
        </select>
    </div>

    <!-- ⭐ 3 PAYMENT OPTIONS -->
    <div class="d-flex justify-content-between gap-2">
        <!-- Option 1: Book Only -->
        <button type="submit" name="actionType" value="Book" 
                class="btn btn-secondary btn-lg">
            <i class="fas fa-calendar-check"></i> Book Only
        </button>
        
        <!-- ⭐ Option 2: Pay Deposit (NEW) -->
        <button type="submit" name="actionType" value="PayDeposit" 
                class="btn btn-warning btn-lg">
            <i class="fas fa-hand-holding-usd"></i> Pay Deposit (30%)
        </button>
        
        <!-- Option 3: Pay Full -->
        <button type="submit" name="actionType" value="Pay" 
                class="btn btn-success btn-lg">
            <i class="fas fa-money-bill-wave"></i> Pay Full
        </button>
    </div>
</form>
```

**Form submission:**
- Cùng 1 form nhưng 3 nút khác `value`
- Server nhận `actionType` parameter
- Switch case để xử lý logic tương ứng

---

## 🔐 AUTHENTICATION & AUTHORIZATION

### Cookie Authentication (MVC)

```csharp
// Login action
var claims = new List<Claim>
{
    new Claim(ClaimTypes.Name, account.Username),
    new Claim(ClaimTypes.Role, accountType.TypeName),
    new Claim(ClaimTypes.Email, account.Email ?? "")
};

var claimsIdentity = new ClaimsIdentity(
    claims, 
    CookieAuthenticationDefaults.AuthenticationScheme);

var authProperties = new AuthenticationProperties
{
    IsPersistent = rememberMe, // "Remember me" checkbox
    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(24)
};

await HttpContext.SignInAsync(
    CookieAuthenticationDefaults.AuthenticationScheme,
    new ClaimsPrincipal(claimsIdentity),
    authProperties);
```

### JWT Authentication (API)

```csharp
// JwtTokenService.cs
public string GenerateToken(Account account, string role)
{
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, account.Username),
        new Claim(JwtRegisteredClaimNames.Email, account.Email ?? ""),
        new Claim(ClaimTypes.Role, role),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: _issuer,
        audience: _audience,
        claims: claims,
        expires: DateTime.UtcNow.AddMinutes(_expirationMinutes),
        signingCredentials: creds
    );

    return new JwtSecurityTokenHandler().WriteToken(token);
}
```

### Authorization trong Controller

```csharp
// Class level - Tất cả actions cần auth
[Authorize]
public class BookingController : Controller
{
    // Action level - Chỉ Admin
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        // ...
    }

    // Code level - Custom logic
    public async Task<IActionResult> Details(int id)
    {
        var booking = await _context.Bookings.FindAsync(id);
        
        // ⭐ Customer chỉ xem được booking của mình
        if (!IsAdmin && booking.Username != CurrentUser)
        {
            return Forbid(); // 403 Forbidden
        }
        
        return View(booking);
    }
}
```

---

## 📊 DATABASE OPERATIONS

### Eager Loading với Include

```csharp
// ⭐ BAD: N+1 queries
var bookings = await _context.Bookings.ToListAsync();
foreach (var booking in bookings)
{
    // Trigger new query cho mỗi booking!
    var room = booking.Room;
    var status = booking.BookingStatus;
}

// ⭐ GOOD: 1 query with JOIN
var bookings = await _context.Bookings
    .Include(b => b.Room)                    // JOIN Rooms
        .ThenInclude(r => r.RoomType)        // JOIN RoomTypes
    .Include(b => b.BookingStatus)           // JOIN BookingStatus
    .Include(b => b.Payments)                // JOIN Payments
    .ToListAsync();
```

### Sorting & Filtering

```csharp
// ⭐ My Bookings - Sorted by newest first
var bookings = await _context.Bookings
    .Include(b => b.Room).ThenInclude(r => r.RoomType)
    .Include(b => b.BookingStatus)
    .Where(b => b.Username == currentUser)
    .OrderByDescending(b => b.BookingDate)   // ⭐ Newest first
    .ToListAsync();
```

### Transaction Handling

```csharp
// ⭐ Example: Check-out với payment
using var transaction = await _context.Database.BeginTransactionAsync();
try
{
    // 1. Update booking status
    booking.BookingStatusId = STATUS_COMPLETED;
    
    // 2. Create payment record
    _context.Payments.Add(new Payment { ... });
    
    // 3. Make room available
    booking.Room.IsAvailable = true;
    
    await _context.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

---

## 🎯 BEST PRACTICES IMPLEMENTED

### 1. Constants cho Magic Numbers
```csharp
private const int STATUS_PENDING = 1;
private const int STATUS_CONFIRMED = 2;
private const int STATUS_CANCELLED = 3;
private const int STATUS_COMPLETED = 4;

private const decimal DEPOSIT_PERCENTAGE = 0.30m;
private const int DEPOSIT_DEADLINE_HOURS = 24;
private const int PAYMENT_DEADLINE_HOURS_BEFORE_CHECKIN = 48;
```

### 2. Async/Await Pattern
```csharp
// ⭐ Tất cả database operations đều async
public async Task<IActionResult> Index()
{
    var bookings = await _context.Bookings.ToListAsync();
    return View(bookings);
}
```

### 3. Null Safety
```csharp
// ⭐ Nullable reference types
public decimal? TotalPrice { get; set; }

// ⭐ Null coalescing
var total = booking.TotalPrice ?? 0m;

// ⭐ Null conditional
var roomName = booking.Room?.RoomName ?? "N/A";
```

### 4. Separation of Concerns
```
Controllers → Handle HTTP, call services
Services → Business logic
Models → Data structure
Views → Presentation
DbContext → Data access
```

### 5. Dependency Injection
```csharp
public class BookingController : Controller
{
    private readonly HotelDbContext _context;
    private readonly IWebHostEnvironment _env;

    // ⭐ DI via constructor
    public BookingController(HotelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }
}
```

---

## 🐛 ERROR HANDLING

### Model Validation
```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(Booking booking)
{
    // ⭐ Check ModelState
    if (!ModelState.IsValid)
    {
        return View(booking);
    }
    
    // Process...
}
```

### Try-Catch với Logging
```csharp
try
{
    await _context.SaveChangesAsync();
}
catch (DbUpdateException ex)
{
    _logger.LogError(ex, "Error saving booking {BookingId}", booking.BookingId);
    TempData["Error"] = "An error occurred while saving the booking.";
    return RedirectToAction(nameof(Index));
}
```

### User-friendly Messages
```csharp
// ⭐ TempData cho messages
TempData["Success"] = "Booking created successfully!";
TempData["Error"] = "Invalid booking dates.";
TempData["Info"] = "Booking is already fully paid.";

// View rendering
@if (TempData["Success"] != null)
{
    <div class="alert alert-success">@TempData["Success"]</div>
}
```

---

## 📈 PERFORMANCE OPTIMIZATION

### 1. Pagination
```csharp
public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
{
    var bookings = await _context.Bookings
        .OrderByDescending(b => b.BookingDate)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();
    
    return View(bookings);
}
```

### 2. Select Only Needed Columns
```csharp
// ⭐ BAD: Load entire entity
var bookings = await _context.Bookings.ToListAsync();

// ⭐ GOOD: Select specific fields
var bookingSummaries = await _context.Bookings
    .Select(b => new
    {
        b.BookingId,
        b.BookingDate,
        b.TotalPrice,
        RoomNumber = b.Room.RoomNumber
    })
    .ToListAsync();
```

### 3. Caching
```csharp
// Cache room types (ít thay đổi)
private static List<RoomType>? _cachedRoomTypes;
private static DateTime _cacheExpiry;

public async Task<List<RoomType>> GetRoomTypesAsync()
{
    if (_cachedRoomTypes == null || DateTime.Now > _cacheExpiry)
    {
        _cachedRoomTypes = await _context.RoomTypes.ToListAsync();
        _cacheExpiry = DateTime.Now.AddHours(1);
    }
    
    return _cachedRoomTypes;
}
```

---

## ✅ KẾT LUẬN CODE

Codebase được tổ chức theo:

1. **Clean Architecture**: Separation of concerns rõ ràng
2. **SOLID Principles**: Đặc biệt Single Responsibility
3. **DRY**: Constants, helper methods, computed properties
4. **Async**: All I/O operations async
5. **Security**: Authorization, validation, CSRF protection
6. **Performance**: Eager loading, pagination, caching
7. **Maintainability**: Clear naming, comments, logging
8. **Scalability**: Background services, DI, loose coupling

**Complexity:**
- Models: Medium (với computed properties)
- Controllers: High (business logic)
- Views: Medium (Razor syntax)
- Services: Medium (background tasks)
- Database: High (25+ tables, relationships)

**Code Quality:**
- Naming: ✅ Descriptive, consistent
- Comments: ✅ XML docs cho public APIs
- Error Handling: ✅ Try-catch, validation
- Testing: ⚠️ Cần thêm unit tests
- Documentation: ✅ Complete

---

**Total Lines of Code:** ~8,000+ lines
**Main Language:** C# 12.0
**Framework:** .NET 8.0
**Database:** SQL Server T-SQL
