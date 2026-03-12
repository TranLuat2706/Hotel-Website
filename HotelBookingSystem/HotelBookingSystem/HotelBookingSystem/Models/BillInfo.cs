using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingSystem.Models;

public partial class BillInfo
{
    [Key]
    public int BillInfoId { get; set; }

    public int PaymentId { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Price { get; set; }

    [ForeignKey("PaymentId")]
    [InverseProperty("BillInfos")]
    public virtual Payment Payment { get; set; } = null!;
}
