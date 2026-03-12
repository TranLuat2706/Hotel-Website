using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Review
{
    [Key]
    public int ReviewId { get; set; }

    public int? CustomerInfoId { get; set; }

    public int? Rating { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? Comment { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }
    
    public int RoomId { get; set; }

    [ForeignKey("CustomerInfoId")]
    [InverseProperty("Reviews")]
    public virtual CustomerInfo CustomerInfo { get; set; } = null!;

    [ForeignKey("RoomId")]
    [InverseProperty("Reviews")]
    public virtual Room Room { get; set; } = null!;
}
