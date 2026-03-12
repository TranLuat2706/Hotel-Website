using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class Account
{
    
    [Key]
    [StringLength(50)]
    public string Username { get; set; } = null!;

    [StringLength(255)]
    public string Password { get; set; } = null!;

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    public int? AccountTypeId { get; set; }

    [ForeignKey("AccountTypeId")]
    [InverseProperty("Accounts")]
    public virtual AccountType? AccountType { get; set; }

    [InverseProperty("UsernameNavigation")]
    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    [InverseProperty("UsernameNavigation")]
    public virtual ICollection<CustomerInfo> CustomerInfos { get; set; } = new List<CustomerInfo>();

    [InverseProperty("UsernameNavigation")]
    public virtual ICollection<Receptionist> Receptionists { get; set; } = new List<Receptionist>();

    [InverseProperty("UsernameNavigation")]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
