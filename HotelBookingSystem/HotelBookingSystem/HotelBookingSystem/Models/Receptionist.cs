using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Receptionist
{
    [Key]
    public int ReceptionistId { get; set; }

    [StringLength(100)]
    public string? FullName { get; set; }

    [StringLength(15)]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(10)]
    public string? Shift { get; set; }

    [StringLength(50)]
    public string? Username { get; set; }

    [InverseProperty("Receptionist")]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    [InverseProperty("Receptionist")]
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    [ForeignKey("Username")]
    [InverseProperty("Receptionists")]
    public virtual Account? UsernameNavigation { get; set; }
}
