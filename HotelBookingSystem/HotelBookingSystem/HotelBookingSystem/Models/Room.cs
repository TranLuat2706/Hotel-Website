using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Room
{
    [Key]
    public int RoomId { get; set; }

    [StringLength(20)]
    public string? RoomNumber { get; set; }

    [StringLength(100)]
    public string? RoomName { get; set; }

    public string? Description { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? Price { get; set; }

    public int? MaxAdults { get; set; }

    public int? MaxChildren { get; set; }

    public bool IsUnderMaintenance { get; set; }

    public bool IsAvailable { get; set; }

    public int? RoomTypeId { get; set; }

    [StringLength(50)]
    public string? Username { get; set; }

    [InverseProperty("Room")]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    [InverseProperty("Room")]
    public virtual ICollection<RoomFacility> RoomFacilities { get; set; } = new List<RoomFacility>();

    [InverseProperty("Room")]
    public virtual ICollection<RoomImage> RoomImages { get; set; } = new List<RoomImage>();

    [InverseProperty("Room")]
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [ForeignKey("RoomTypeId")]
    [InverseProperty("Rooms")]
    public virtual RoomType? RoomType { get; set; }

    [ForeignKey("Username")]
    [InverseProperty("Rooms")]
    public virtual Account? UsernameNavigation { get; set; }

    [NotMapped]
    public IFormFile? MainImageFile { get; set; }
}
