using System.ComponentModel.DataAnnotations;

namespace HotelBookingSystem.DTOs
{
    public class CreateReviewDto
    {
        [Required]
        public int RoomId { get; set; }

        [Required, Range(1, 5)]
        public int Rating { get; set; }

        [Required, MinLength(5)]
        public string Comment { get; set; } = string.Empty;

        public string? CustomerName { get; set; } = "Guest";
    }
}
