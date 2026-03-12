using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Booking
{
    [Key]
    public int BookingId { get; set; }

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

    // Deposit & Payment Tracking
    [Column(TypeName = "decimal(10, 2)")]
    public decimal? DepositAmount { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? DepositPaid { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? PaymentDeadline { get; set; }

    // Booking Timestamp
    [Column(TypeName = "datetime")]
    public DateTime? BookingDate { get; set; }

    // Cancellation Info
    [Column(TypeName = "datetime")]
    public DateTime? CancellationDate { get; set; }

    [StringLength(500)]
    public string? CancellationReason { get; set; }

    [ForeignKey("BookingStatusId")]
    [InverseProperty("Bookings")]
    public virtual BookingStatus? BookingStatus { get; set; }

    [InverseProperty("Booking")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("ReceptionistId")]
    [InverseProperty("Bookings")]
    public virtual Receptionist? Receptionist { get; set; }

    [ForeignKey("RoomId")]
    [InverseProperty("Bookings")]
    public virtual Room? Room { get; set; }

    [ForeignKey("Username")]
    [InverseProperty("Bookings")]
    public virtual Account? UsernameNavigation { get; set; }

    // Computed Properties
    [NotMapped]
    public DateTime? DepositDeadline => BookingDate?.AddHours(24);

    [NotMapped]
    public bool IsDepositPaid => (DepositPaid ?? 0) >= (DepositAmount ?? 0) && (DepositAmount ?? 0) > 0;

    [NotMapped]
    public decimal RemainingAmount => (TotalPrice ?? 0) - (DepositPaid ?? 0) - Payments.Sum(p => p.Amount ?? 0);

    [NotMapped]
    public bool IsFullyPaid => RemainingAmount <= 0;

    [NotMapped]
    public bool IsPaymentOverdue => PaymentDeadline.HasValue && DateTime.Now > PaymentDeadline.Value && !IsFullyPaid;

    [NotMapped]
    public bool IsDepositOverdue => DepositDeadline.HasValue && DateTime.Now > DepositDeadline.Value && !IsDepositPaid;
}
