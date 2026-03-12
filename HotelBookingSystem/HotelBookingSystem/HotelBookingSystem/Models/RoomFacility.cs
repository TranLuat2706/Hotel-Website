using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class RoomFacility
{
    [Key]
    public int FacilityId { get; set; }

    [StringLength(100)]
    public string? FacilityName { get; set; }

    public int? RoomId { get; set; }

    [ForeignKey("RoomId")]
    [InverseProperty("RoomFacilities")]
    public virtual Room? Room { get; set; }
}
