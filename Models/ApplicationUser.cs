using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using TripMate.Enums;

namespace TripMate.Models
{
    //Inherits all fields from IdentityUser (like Email, PasswordHash, etc.)
    public class ApplicationUser : IdentityUser
    {

            public override string? PhoneNumber { get; set; }

        

        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        
        public string? CarMake { get; set; }  
        public string? CarModel { get; set; } 
        public int? CarYear { get; set; }   
        public string? CarColor { get; set; }  
        public string? CarPlate { get; set; } 
        public string? Bio { get; set; } 

        [NotMapped]
        public double AverageRating => Ratings != null && Ratings.Count > 0
    ? Ratings.Average(r => r.Score) : 0;
        [NotMapped]
        public int ReviewCount => Ratings?.Count ?? 0;
        public string? ProfilePictureUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool? PrefAllowsSmoking { get; set; }
        public bool? PrefAllowsPets { get; set; }
        public bool? PrefAllowsEating { get; set; }
        public bool? PrefAllowsMusic { get; set; }
        public bool? PrefAirConditioning { get; set; }

        public TripTalkativeness? PrefTalkativeness { get; set; }
        public TripPickupFlexibility? PrefPickupFlexibility { get; set; }
        public TripPaymentMethods PrefPaymentMethods { get; set; } = TripPaymentMethods.None;
        public TripMaxLuggageSize? PrefMaxLuggageSize { get; set; }
        public ICollection<Trip>? Trips { get; set; }
        public ICollection<Booking>? Bookings { get; set; }
        public ICollection<Rating>? Ratings { get; set; }


        public ICollection<Message>? SentMessages { get; set; }
        public ICollection<Message>? ReceivedMessages { get; set; }
        public ICollection<Notification>? Notifications { get; set; }

    }
}
