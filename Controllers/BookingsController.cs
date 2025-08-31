using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using TripMate.Data;
using TripMate.Enums;
using TripMate.Hubs;
using TripMate.Models;
using TripMate.Services;
using Microsoft.AspNetCore.Identity;

namespace TripMate.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<TripsHub> _hub;                 
        private readonly IHubContext<NotificationsHub> _notif;       



        public BookingsController(
            ApplicationDbContext context,
            IHubContext<TripsHub> hub,
            IHubContext<NotificationsHub> notif)
        {
            _context = context;
            _hub = hub;
            _notif = notif;
        }

        private async Task BroadcastSeatsAsync(int tripId)
        {
            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null) return;

            var seatsLeft = Math.Max(0, trip.TotalSeats - trip.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .Sum(b => b.SeatsBooked));

            await _hub.Clients.Group($"trip-{tripId}")
                .SendAsync("SeatsUpdated", new { tripId, availableSeats = seatsLeft });
        }

        public async Task<IActionResult> Index()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var myBookings = await _context.Bookings
                .Include(b => b.Trip)
                .Include(b => b.User)
                .Where(b => b.UserId == currentUserId)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(myBookings);
        }

        // GET: Bookings/Create?tripId=5
        public async Task<IActionResult> Create(int? tripId)
        {
            if (tripId == null) return NotFound();

            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null || trip.Status != TripStatus.Open)
                return NotFound();

            ViewBag.Trip = trip;
            return View(new Booking { TripId = trip.Id });
        }
        // POST: Bookings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TripId,SeatsBooked")] Booking booking)
        {
            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .FirstOrDefaultAsync(t => t.Id == booking.TripId);

            if (trip == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            if (trip.UserId == currentUserId)
            {
                TempData["Error"] = "Не можете да резервирате собственото си пътуване.";
                return RedirectToAction("Details", "Trips", new { id = trip.Id });
            }

            if (trip.Status != TripStatus.Open || trip.DepartureDateTime <= DateTime.Now)
            {
                TempData["Error"] = "Това пътуване не е достъпно за резервация.";
                return RedirectToAction("Details", "Trips", new { id = trip.Id });
            }

            var confirmedSeats = trip.Bookings?
                .Where(b => b.Status == BookingStatus.Confirmed)
                .Sum(b => b.SeatsBooked) ?? 0;

            var seatsLeft = Math.Max(0, trip.TotalSeats - confirmedSeats);
            if (booking.SeatsBooked <= 0 || booking.SeatsBooked > seatsLeft)
            {
                ModelState.AddModelError("SeatsBooked", $"Свободни места: {seatsLeft}.");
                ViewBag.Trip = trip;
                return View(booking);
            }

            booking.UserId = currentUserId;
            booking.BookingDate = DateTime.Now;
            booking.Status = BookingStatus.Pending;
            booking.TotalPrice = trip.Price * booking.SeatsBooked;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync(); 

            _context.Notifications.Add(new Notification
            {
                UserId = trip.UserId, 

                Message = $"Нова заявка от {User.Identity?.Name} за {trip.FromCity} → {trip.ToCity} (места: {booking.SeatsBooked})",
                CreatedAt = DateTime.Now,
                IsRead = false,
                Type = NotificationType.Booking, 
                TripId = trip.Id,
                BookingId = booking.Id                
            });
            await _context.SaveChangesAsync();

            await _notif.Clients.Group($"user-{trip.UserId}")
                .SendAsync("Notify", new
                {
                    title = "Нова заявка за резервация",
                    message = $"От: {User.Identity?.Name} • Места: {booking.SeatsBooked}",
                    url = Url.Action("Index", "Notifications")
                });

            await BroadcastSeatsAsync(trip.Id);

            TempData["Success"] = "Заявката за резервация е изпратена.";
            return RedirectToAction("Details", "Trips", new { id = trip.Id });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var booking = await _context.Bookings
               .Include(b => b.Trip)
        .ThenInclude(t => t.User)       
    .Include(b => b.Trip)
        .ThenInclude(t => t.Bookings)
    .FirstOrDefaultAsync(b => b.Id == id);


            if (booking == null)
            {
                TempData["Error"] = "Резервацията не беше намерена.";
                return RedirectToAction("Index", "Trips");
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (booking.Trip.UserId != currentUserId) return Forbid();

            if (booking.Trip.Status != TripStatus.Open || booking.Trip.DepartureDateTime <= DateTime.Now)
            {
                TempData["Error"] = "Пътуването не е достъпно за потвърждение.";
                return RedirectToAction("Details", "Trips", new { id = booking.TripId });
            }

            var confirmedSeats = booking.Trip.Bookings?
                .Where(b => b.Status == BookingStatus.Confirmed)
                .Sum(b => b.SeatsBooked) ?? 0;

            var seatsLeft = Math.Max(0, booking.Trip.TotalSeats - confirmedSeats);
            if (booking.SeatsBooked > seatsLeft)
            {
                TempData["Error"] = "Недостатъчно свободни места за потвърждение.";
                return RedirectToAction("Details", "Trips", new { id = booking.TripId });
            }

            booking.Status = BookingStatus.Confirmed;

            _context.Notifications.Add(new Notification
            {
                UserId = booking.UserId,
                Message = $"Вашата резервация за {booking.Trip.FromCity} → {booking.Trip.ToCity} беше ПРИЕТА.",
                CreatedAt = DateTime.Now,
                IsRead = false,
                Type = NotificationType.BookingConfirmed,
                TripId = booking.TripId
            });

            await _context.SaveChangesAsync();

            await _notif.Clients.Group($"user-{booking.UserId}")
                .SendAsync("Notify", new
                {
                    title = "Резервация приета",
                    message = $"{booking.Trip.FromCity} → {booking.Trip.ToCity}",
                    url = Url.Action("Details", "Trips", new { id = booking.TripId })
                });
            await _notif.Clients.Group($"user-{booking.UserId}")
                .SendAsync("bookingAccepted", new
                {
                    tripId = booking.TripId,
                    driverId = booking.Trip.UserId,
                    driverName = booking.Trip.User?.UserName ?? "Шофьор",
                    driverAvatar = string.IsNullOrWhiteSpace(booking.Trip.User?.ProfilePictureUrl)
                                   ? "/images/default-avatar.png"
                                   : booking.Trip.User!.ProfilePictureUrl
                });


            await BroadcastSeatsAsync(booking.TripId);

            TempData["Success"] = "Резервацията беше потвърдена.";
            return RedirectToAction("Details", "Trips", new { id = booking.TripId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.Trip)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                TempData["Error"] = "Резервацията не беше намерена.";
                return RedirectToAction("Index", "Trips");
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (booking.Trip.UserId != currentUserId) return Forbid();

            booking.Status = BookingStatus.Cancelled;

            _context.Notifications.Add(new Notification
            {
                UserId = booking.UserId,
                Message = $"Вашата резервация за {booking.Trip.FromCity} → {booking.Trip.ToCity} беше ОТХВЪРЛЕНА.",
                CreatedAt = DateTime.Now,
                IsRead = false,
                Type = NotificationType.BookingRejected,
                TripId = booking.TripId
            });

            await _context.SaveChangesAsync();

            await _notif.Clients.Group($"user-{booking.UserId}")
                .SendAsync("Notify", new
                {
                    title = "Резервация отхвърлена",
                    message = $"{booking.Trip.FromCity} → {booking.Trip.ToCity}",
                    url = Url.Action("Details", "Trips", new { id = booking.TripId })
                });

            await BroadcastSeatsAsync(booking.TripId);

            TempData["Success"] = "Резервацията беше отхвърлена.";
            return RedirectToAction("Details", "Trips", new { id = booking.TripId });
        }

        [Authorize]
        public async Task<IActionResult> MyReservations()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var ratedTripIds = await _context.Ratings
                .Where(r => r.ReviewerId == userId)
                .Select(r => r.TripId)
                .ToListAsync();

            var bookings = await _context.Bookings
                .Where(b => b.UserId == userId)
                .Include(b => b.Trip).ThenInclude(t => t.User)   
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            ViewBag.RatedTripIds = new HashSet<int>(ratedTripIds);
            return View(bookings); 
        }

    }
}
