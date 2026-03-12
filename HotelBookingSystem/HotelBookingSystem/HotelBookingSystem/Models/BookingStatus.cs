using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class BookingStatus
{
    [Key]
    public int BookingStatusId { get; set; }

    [StringLength(100)]
    public string? StatusName { get; set; }

    [InverseProperty("BookingStatus")]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
