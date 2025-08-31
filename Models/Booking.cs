using System.ComponentModel.DataAnnotations;
using TripMate.Enums;

namespace TripMate.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required]
        public int TripId { get; set; }
        public Trip? Trip { get; set; }

        [Required]
        public string UserId { get; set; }
        public ApplicationUser? User { get; set; }

        [Range(1, int.MaxValue)]
        public int SeatsBooked { get; set; }

        public DateTime BookingDate { get; set; } = DateTime.Now;

        public BookingStatus Status { get; set; } = BookingStatus.Pending;
        public decimal? TotalPrice { get; set; }
    }
}
