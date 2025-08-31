using System;
using TripMate.Enums;

namespace TripMate.Models
{
    public class Notification
    {
        public int Id { get; set; }
        public string Message { get; set; } = default!;
        public bool IsRead { get; set; } = false;
        public NotificationType Type { get; set; } = NotificationType.System;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string UserId { get; set; } = default!;
        public ApplicationUser? User { get; set; }

        public int? TripId { get; set; }
        public Trip? Trip { get; set; }    

        public int? BookingId { get; set; }
        public Booking? Booking { get; set; }
    }
}
