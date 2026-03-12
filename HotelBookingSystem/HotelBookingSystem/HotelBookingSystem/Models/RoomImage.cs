using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class RoomImage
{
    [Key]
    public int RoomImageId { get; set; }

    [StringLength(255)]
    public string? ImageUrl { get; set; }

    public int? RoomId { get; set; }

    [StringLength(255)]
    public string? Location { get; set; }

    public bool? IsMain { get; set; }

    [ForeignKey("RoomId")]
    [InverseProperty("RoomImages")]
    public virtual Room? Room { get; set; }
}
