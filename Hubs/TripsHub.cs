using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TripMate.Data;
using TripMate.Enums;
using TripMate.Models;

namespace TripMate.Hubs;

[Authorize]
public class TripsHub : Hub
{
    private readonly ApplicationDbContext _db;
    public TripsHub(ApplicationDbContext db) => _db = db;

    public async Task JoinTripGroup(int tripId)
    {
        if (!await CanJoinTripAsync(tripId, Context.User))
            throw new HubException("Not allowed to join this trip group.");
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(tripId));
    }

    public Task LeaveTripGroup(int tripId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(tripId));

    private static string GroupName(int tripId) => $"trip-{tripId}";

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
