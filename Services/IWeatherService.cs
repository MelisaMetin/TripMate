using System;
using System.Threading.Tasks;

namespace TripMate.Services
{
    public interface IWeatherService
    {
        Task<string?> GetWeatherAsync(string city, DateTime dateTime);
    }
}
