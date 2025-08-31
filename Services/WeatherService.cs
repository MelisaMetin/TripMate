using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System;
using TripMate.Services;

namespace TripMate.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _httpClient;
        private const string ApiKey = "860f2f1bf74973e83dcb1aecdac84968";
        private const string BaseUrl = "https://api.openweathermap.org/data/2.5/forecast";

        public WeatherService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string?> GetWeatherAsync(string city, DateTime dateTime)
        {
            try
            {
                var url = $"{BaseUrl}?q={city}&appid={ApiKey}&units=metric";
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return "Weather unavailable";

                var content = await response.Content.ReadAsStringAsync();

                using var jsonDoc = JsonDocument.Parse(content);
                var root = jsonDoc.RootElement;

                var forecasts = root.GetProperty("list");
                JsonElement? closestForecast = null;
                double minDiff = double.MaxValue;

                foreach (var forecast in forecasts.EnumerateArray())
                {
                    var forecastTime = forecast.GetProperty("dt").GetInt64();
                    var forecastDateTime = DateTimeOffset.FromUnixTimeSeconds(forecastTime).DateTime;
                    var diff = Math.Abs((forecastDateTime - dateTime).TotalHours);

                    if (diff < minDiff)
                    {
                        minDiff = diff;
                        closestForecast = forecast;
                    }
                }

                if (closestForecast.HasValue)
                {
                    var temp = closestForecast.Value.GetProperty("main").GetProperty("temp").GetDecimal();
                    var description = closestForecast.Value
                        .GetProperty("weather")[0]
                        .GetProperty("description")
                        .GetString();

                    return $"{description}, {temp}°C";
                }

                return "Weather unavailable";
            }
            catch (Exception)
            {
                return "Error retrieving weather";
            }
        }
    }
}
