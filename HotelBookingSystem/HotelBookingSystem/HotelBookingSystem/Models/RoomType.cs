using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class RoomType
{
    [Key]
    public int RoomTypeId { get; set; }

    [StringLength(100)]
    public string? RoomTypeName { get; set; }

    public string? Description { get; set; }

    public string? Amenities { get; set; }

    [StringLength(255)]
    public string? ImageUrl { get; set; }

    [InverseProperty("RoomType")]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
