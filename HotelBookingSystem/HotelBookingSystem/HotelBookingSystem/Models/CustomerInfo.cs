using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class CustomerInfo
{
    [Key]
    public int CustomerInfoId { get; set; }

    [StringLength(100)]
    public string? FullName { get; set; }

    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? Username { get; set; }

    [StringLength(15)]
    public string? Phone { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [StringLength(10)]
    public string? Gender { get; set; }

    [InverseProperty("CustomerInfo")]
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [ForeignKey("Username")]
    [InverseProperty("CustomerInfos")]
    public virtual Account? UsernameNavigation { get; set; }
}
