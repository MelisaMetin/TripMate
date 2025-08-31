using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using TripMate.Enums;

namespace TripMate.Models
{
    public class Trip
    {

        public int Id { get; set; }

        
        [Required(ErrorMessage = "From City is required")]
        public string FromCity { get; set; }

        [Required(ErrorMessage = "To City is required")]
        public string ToCity { get; set; }

        [Required(ErrorMessage = "Departure Date and Time is required")]
        public DateTime DepartureDateTime { get; set; }


        public int TotalSeats { get; set; }

        [NotMapped]
        public int SeatsLeft => TotalSeats - (Bookings?.Where(b => b.Status == BookingStatus.Confirmed).Sum(b => b.SeatsBooked) ?? 0);

        
        [Range(0, double.MaxValue, ErrorMessage = "Price must be a positive value")]
        public decimal Price { get; set; }

        public string? Weather { get; set; }


        [MaxLength(500, ErrorMessage = "Description can't be longer than 500 characters")]
        public string? Description { get; set; }

        public TripStatus Status { get; set; } = TripStatus.Open;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        
        public string UserId { get; set; } 
        public ApplicationUser? User { get; set; }

        public ICollection<Booking>? Bookings { get; set; }
        public ICollection<Rating>? Ratings { get; set; }
        public ICollection<Message>? Messages { get; set; }
        public ICollection<Notification>? Notifications { get; set; }


        public bool? AllowsSmoking { get; set; }
        public bool? AllowsPets { get; set; }
        public bool? AllowsEating { get; set; }
        public bool? AllowsMusic { get; set; }
        public bool? AirConditioning { get; set; }

        public TripTalkativeness? Talkativeness { get; set; }
        public TripPickupFlexibility? PickupFlexibility { get; set; }
        public TripPaymentMethods PaymentMethods { get; set; } = TripPaymentMethods.None;
        public TripMaxLuggageSize? MaxLuggageSize { get; set; }
    }
}
