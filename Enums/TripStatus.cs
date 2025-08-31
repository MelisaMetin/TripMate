using System.ComponentModel.DataAnnotations;

namespace TripMate.Enums
{
    public enum TripStatus
    {
        [Display(Name = "Open")]
        Open,

        [Display(Name = "Full")]
        Full,

        [Display(Name = "Completed")]
        Completed,

        [Display(Name = "Cancelled")]
        Cancelled
    }
}
