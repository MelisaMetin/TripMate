using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripMate.Data;
using TripMate.Enums;
using TripMate.Models;
using TripMate.Services;

namespace TripMate.Controllers
{
    [Authorize]
    public class TripsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWeatherService _weatherService;
        private readonly IEmailService _emailService;

        private static bool HasCarInfo(ApplicationUser u)
        {
            return !string.IsNullOrWhiteSpace(u.CarMake)
                && !string.IsNullOrWhiteSpace(u.CarModel)
                && u.CarYear != null;
        }

        public TripsController(
            ApplicationDbContext context,
            IWeatherService weatherService,
            IEmailService emailService)
        {
            _context = context;
            _weatherService = weatherService;
            _emailService = emailService;
        }

        // GET: /Trips
        public async Task<IActionResult> Index(
            string? fromCity,
            string? toCity,
            DateTime? date,
            bool? allowsSmoking,
            bool? allowsPets,
            bool? allowsEating,
            bool? allowsMusic,
            [FromQuery] TripPaymentMethods[]? paymentMethods)
        {
            var now = DateTime.Now;

            var query = _context.Trips
                .Include(t => t.User)
                    .ThenInclude(u => u.Ratings)
                .Include(t => t.Bookings)
                .AsQueryable();

            var toComplete = await query
                .Where(t => t.Status == TripStatus.Open && t.DepartureDateTime < now)
                .ToListAsync();

            foreach (var t in toComplete)
                t.Status = TripStatus.Completed;

            if (toComplete.Count > 0)
                await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(fromCity))
                query = query.Where(t => t.FromCity.Contains(fromCity));
            if (!string.IsNullOrWhiteSpace(toCity))
                query = query.Where(t => t.ToCity.Contains(toCity));
            if (date.HasValue)
            {
                var d = date.Value.Date;
                var next = d.AddDays(1);
                query = query.Where(t => t.DepartureDateTime >= d && t.DepartureDateTime < next);
            }

            if (allowsSmoking.HasValue) query = query.Where(t => t.AllowsSmoking == allowsSmoking);
            if (allowsPets.HasValue) query = query.Where(t => t.AllowsPets == allowsPets);
            if (allowsEating.HasValue) query = query.Where(t => t.AllowsEating == allowsEating);
            if (allowsMusic.HasValue) query = query.Where(t => t.AllowsMusic == allowsMusic);

            if (paymentMethods != null && paymentMethods.Length > 0)
            {
                foreach (var pm in paymentMethods)
                {
                    var flag = pm;
                    query = query.Where(t => (t.PaymentMethods & flag) == flag);
                }
            }

            var trips = await query
                .AsNoTracking()
                .OrderBy(t => t.DepartureDateTime)
                .ToListAsync();

            var driverRatings = await _context.Ratings
                .AsNoTracking()
                .GroupBy(r => r.UserId)               
                .Select(g => new {
                    UserId = g.Key,
                    Avg = g.Average(x => x.Score),
                    Cnt = g.Count()
                })
                .ToListAsync();

            ViewBag.RatingAvg = driverRatings.ToDictionary(x => x.UserId, x => Math.Round(x.Avg, 1));
            ViewBag.RatingCnt = driverRatings.ToDictionary(x => x.UserId, x => x.Cnt);

            return View(trips);
        }

        // GET: /Trips/Details/5
        [AllowAnonymous]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] 
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var trip = await _context.Trips
                .AsNoTracking()                        
                .Include(t => t.User)
                .Include(t => t.Bookings)
                .Include(t => t.Ratings)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();

            if (trip.Status == TripStatus.Open && trip.DepartureDateTime < DateTime.Now)
            {
                trip.Status = TripStatus.Completed;
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool myBookingConfirmed = trip.Bookings?.Any(b => b.UserId == currentUserId && b.Status == BookingStatus.Confirmed) ?? false;
            bool alreadyRated = await _context.Ratings.AsNoTracking()
                .AnyAsync(r => r.TripId == trip.Id && r.ReviewerId == currentUserId);

            ViewBag.CanRate =
                trip.Status == TripStatus.Completed &&
                myBookingConfirmed &&
                trip.UserId != currentUserId &&
                !alreadyRated;

            return View(trip);
        }
        // GET: /Trips/Create
        public async Task<IActionResult> Create()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FindAsync(currentUserId);
            if (user == null) return Unauthorized();

            if (!HasCarInfo(user))
            {
                TempData["Error"] = "Моля, попълнете информация за автомобила си, преди да създадете пътуване.";
                return RedirectToAction("Edit", "Profiles");
            }

            var trip = new Trip
            {
                AllowsSmoking = user.PrefAllowsSmoking,
                AllowsPets = user.PrefAllowsPets,
                AllowsEating = user.PrefAllowsEating,
                AllowsMusic = user.PrefAllowsMusic,
                AirConditioning = user.PrefAirConditioning,
                Talkativeness = user.PrefTalkativeness,
                PickupFlexibility = user.PrefPickupFlexibility,
                MaxLuggageSize = user.PrefMaxLuggageSize,
                PaymentMethods = user.PrefPaymentMethods
            };

            return View(trip);
        }

        // POST: /Trips/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("FromCity,ToCity,DepartureDateTime,TotalSeats,Price,Description,AllowsSmoking,AllowsPets,AllowsEating,AllowsMusic,AirConditioning,Talkativeness,PickupFlexibility,MaxLuggageSize")]
            Trip trip,
            [FromForm] TripPaymentMethods[]? paymentMethods)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == null) return Unauthorized();

            var user = await _context.Users.FindAsync(currentUserId);
            if (user == null) return Unauthorized();

            if (!HasCarInfo(user))
            {
                TempData["Error"] = "Моля, попълнете информация за автомобила си, преди да създадете пътуване.";
                return RedirectToAction("Edit", "Profiles");
            }

            trip.UserId = currentUserId;
            trip.Status = TripStatus.Open;

            if (string.IsNullOrWhiteSpace(trip.FromCity))
                ModelState.AddModelError(nameof(trip.FromCity), "Изисква се град на тръгване.");
            if (string.IsNullOrWhiteSpace(trip.ToCity))
                ModelState.AddModelError(nameof(trip.ToCity), "Изисква се град на пристигане.");
            if (trip.DepartureDateTime <= DateTime.Now)
                ModelState.AddModelError(nameof(trip.DepartureDateTime), "Часът на тръгване трябва да е в бъдеще.");
            if (trip.TotalSeats <= 0)
                ModelState.AddModelError(nameof(trip.TotalSeats), "Брой места трябва да е > 0.");
            if (trip.Price < 0)
                ModelState.AddModelError(nameof(trip.Price), "Цената не може да е отрицателна.");

            ModelState.Remove(nameof(Trip.UserId));
            ModelState.Remove(nameof(Trip.Status));
            ModelState.Remove(nameof(Trip.PaymentMethods));
            ModelState.Remove(nameof(Trip.Weather));

            if (!ModelState.IsValid)
                return View(trip);

            trip.PaymentMethods = TripPaymentMethods.None;
            if (paymentMethods != null)
                foreach (var pm in paymentMethods) trip.PaymentMethods |= pm;

            try
            {
                trip.Weather = await _weatherService.GetWeatherAsync(trip.FromCity, trip.DepartureDateTime);
            }
            catch
            {
                trip.Weather = "Unavailable";
            }

            _context.Add(trip);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Пътуването е създадено.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Trips/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var trip = await _context.Trips.FindAsync(id);
            if (trip == null) return NotFound();
            if (!IsOwner(trip)) return Forbid();
            if (trip.Status != TripStatus.Open)
            {
                TempData["Error"] = "You can only edit trips that are currently open.";
                return RedirectToAction(nameof(Index));
            }

            return View(trip);
        }

        // POST: /Trips/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,FromCity,ToCity,DepartureDateTime,TotalSeats,Price,Description,AllowsSmoking,AllowsPets,AllowsEating,AllowsMusic")]
            Trip updatedTrip,
            [FromForm] TripPaymentMethods[]? paymentMethods)
        {
            if (id != updatedTrip.Id) return NotFound();

            var dbTrip = await _context.Trips.FirstOrDefaultAsync(t => t.Id == id);
            if (dbTrip == null) return NotFound();
            if (!IsOwner(dbTrip)) return Forbid();
            if (dbTrip.Status != TripStatus.Open)
            {
                TempData["Error"] = "You can only edit trips that are currently open.";
                return RedirectToAction(nameof(Index));
            }
            if (!ModelState.IsValid) return View(updatedTrip);

            dbTrip.FromCity = updatedTrip.FromCity;
            dbTrip.ToCity = updatedTrip.ToCity;
            dbTrip.DepartureDateTime = updatedTrip.DepartureDateTime;
            dbTrip.TotalSeats = updatedTrip.TotalSeats;
            dbTrip.Price = updatedTrip.Price;
            dbTrip.Description = updatedTrip.Description;

            dbTrip.AllowsSmoking = updatedTrip.AllowsSmoking;
            dbTrip.AllowsPets = updatedTrip.AllowsPets;
            dbTrip.AllowsEating = updatedTrip.AllowsEating;
            dbTrip.AllowsMusic = updatedTrip.AllowsMusic;

            dbTrip.Talkativeness = updatedTrip.Talkativeness;
            dbTrip.PickupFlexibility = updatedTrip.PickupFlexibility;
            dbTrip.MaxLuggageSize = updatedTrip.MaxLuggageSize;
            dbTrip.AirConditioning = updatedTrip.AirConditioning;

            dbTrip.PaymentMethods = TripPaymentMethods.None;
            if (paymentMethods != null)
                foreach (var pm in paymentMethods) dbTrip.PaymentMethods |= pm;

            _context.Update(dbTrip);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Trip updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Trips/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var trip = await _context.Trips
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();
            if (!IsOwner(trip)) return Forbid();

            return View(trip);
        }

        // POST: /Trips/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();
            if (!IsOwner(trip)) return Forbid();

            if (trip.Status == TripStatus.Open)
            {
                TempData["Error"] = "You cannot delete an ongoing trip. Please cancel it first.";
                return RedirectToAction(nameof(Index));
            }

            _context.Trips.Remove(trip);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Trip successfully deleted.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Trips/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();
            if (!IsOwner(trip)) return Forbid();

            if (trip.Status != TripStatus.Open)
            {
                TempData["Error"] = "Only Open trips can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            trip.Status = TripStatus.Cancelled;

            var confirmed = trip.Bookings?
                .Where(b => b.Status == BookingStatus.Confirmed)
                .ToList() ?? new System.Collections.Generic.List<Booking>();

            foreach (var b in confirmed)
            {
                var passenger = await _context.Users.FindAsync(b.UserId);

                _context.Notifications.Add(new Notification
                {
                    UserId = passenger!.Id,
                    Message = $"Your trip from {trip.FromCity} to {trip.ToCity} has been cancelled by the driver.",
                    CreatedAt = DateTime.Now,
                    IsRead = false,
                    Type = NotificationType.TripCancelled
                });

                if (!string.IsNullOrWhiteSpace(passenger.Email))
                {
                    await _emailService.SendEmailAsync(
                        passenger.Email,
                        "❌ Trip Cancellation Notice",
                        $@"Hello {passenger.FirstName},<br/><br/>
                           Your trip from <b>{trip.FromCity}</b> to <b>{trip.ToCity}</b> was <b>cancelled</b> by the driver.<br/><br/>
                           - TripMate Team");
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Trip cancelled and passengers notified.";
            return RedirectToAction(nameof(Index));
        }

        private bool IsOwner(Trip trip)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return trip.UserId == currentUserId;
        }
    }
}
