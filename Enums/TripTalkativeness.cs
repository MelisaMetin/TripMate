using System.ComponentModel.DataAnnotations;

namespace TripMate.Enums
{
    public enum TripTalkativeness
    {
        [Display(Name = "Мълчалив")]
        Quiet = 0,

        [Display(Name = "Нормален")]
        Normal = 1,

        [Display(Name = "Разговорлив")]
        Chatty = 2
    }

    public enum TripPickupFlexibility
    {
        [Display(Name = "Строго")]
        Strict = 0,

        [Display(Name = "Гъвкав")]
        Flexible = 1
    }

    public enum TripMaxLuggageSize
    {
        [Display(Name = "Малък")]
        Small = 0,

        [Display(Name = "Среден")]
        Medium = 1,

        [Display(Name = "Голям")]
        Large = 2
    }
}
