using System;

namespace TripMate.Enums
{
    [Flags]
    public enum TripPaymentMethods
    {
        None = 0,
        Cash = 1 << 0,
        Revolut = 1 << 1,
        Card = 1 << 2
    }
}

