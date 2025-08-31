using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TripMate.Data;
using TripMate.Enums;

namespace TripMate.Hubs
{
    [Authorize]
    public class DriverLocationHub : Hub
    {
        private readonly ApplicationDbContext _db;
        private readonly IMemoryCache _cache;

        public DriverLocationHub(ApplicationDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task JoinTripGroup(int tripId)
        {
            if (!await CanJoinTripAsync(tripId, Context.User))
                throw new HubException("Not allowed.");
            await Groups.AddToGroupAsync(Context.ConnectionId, $"trip-{tripId}");
        }

        public Task LeaveTripGroup(int tripId) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, $"trip-{tripId}");

        public async Task UpdateLocation(int tripId, double lat, double lng)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isDriver = await _db.Trips.AnyAsync(t => t.Id == tripId && t.UserId == userId);
            if (!isDriver) throw new HubException("Only the driver can update location.");

            var throttleKey = $"loc-throttle:{tripId}";
            if (_cache.TryGetValue(throttleKey, out _)) return;
            _cache.Set(throttleKey, true, TimeSpan.FromSeconds(3));

            var payload = new { tripId, lat, lng, ts = DateTime.UtcNow };

            _cache.Set($"loc:{tripId}", payload, TimeSpan.FromMinutes(30));

            await Clients.Group($"trip-{tripId}")
                .SendAsync("LocationUpdated", payload);
        }

        public Task<object?> GetLastLocation(int tripId)
        {
            _cache.TryGetValue<object>($"loc:{tripId}", out var last);
            return Task.FromResult(last);
        }

        private async Task<bool> CanJoinTripAsync(int tripId, ClaimsPrincipal? user)
        {
            if (user is null) return false;
            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId is null) return false;

            var isDriver = await _db.Trips.AnyAsync(t => t.Id == tripId && t.UserId == userId);
            if (isDriver) return true;

            var hasBooking = await _db.Bookings
                .AnyAsync(b => b.TripId == tripId && b.UserId == userId && b.Status != BookingStatus.Cancelled);

            return hasBooking;
        }
    }
}
