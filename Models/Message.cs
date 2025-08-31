using System.ComponentModel.DataAnnotations;

namespace TripMate.Models
{
    public class Message
    {
        public int Id { get; set; }

        [Required]
        public string SenderId { get; set; }
        public ApplicationUser? Sender { get; set; }

        [Required]
        public string ReceiverId { get; set; }
        public ApplicationUser? Receiver { get; set; }

        [Required]
        public int TripId { get; set; }
        public Trip? Trip { get; set; }

        [Required(ErrorMessage = "Message content is required.")]
        [StringLength(1000)]
        public string Content { get; set; }

        public DateTime SentAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;
    }

}
