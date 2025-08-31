using System.ComponentModel.DataAnnotations;

namespace TripMate.Models
{
    public class Rating
    {
        public int Id { get; set; }

        [Range(1, 5)]
        public int Score { get; set; }

        [MaxLength(500)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string UserId { get; set; }
        public ApplicationUser? User { get; set; }

        public int TripId { get; set; }
        public Trip? Trip { get; set; }

        public string ReviewerId { get; set; } = default!;
        public ApplicationUser? Reviewer { get; set; }
        
    }
}
