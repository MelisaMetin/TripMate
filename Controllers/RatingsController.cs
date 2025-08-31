using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripMate.Data;
using TripMate.Enums;
using TripMate.Models;

namespace TripMate.Controllers
{
    [Authorize]
    public class RatingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RatingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Ratings/Create?tripId=5
        public async Task<IActionResult> Create(int tripId)
        {
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
            if (currentUser == null) return Unauthorized();

            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .Include(t => t.Ratings)
                .FirstOrDefaultAsync(t => t.Id == tripId);

            if (trip == null) return NotFound();

            // Rule 1: Must be booked
            bool isPassenger = trip.Bookings.Any(b => b.UserId == currentUser.Id && b.Status == BookingStatus.Confirmed);
            if (!isPassenger)
            {
                TempData["Error"] = "Only passengers who booked the trip can rate it.";
                return RedirectToAction("Details", "Trips", new { id = tripId });
            }

            // Rule 2: Trip must be completed
            var isCompleted = trip.Status == TripStatus.Completed || trip.DepartureDateTime <= DateTime.Now;
            if (!isCompleted)
            {
                TempData["Error"] = "You can only rate trips that have been completed.";
                return RedirectToAction("Details", "Trips", new { id = tripId });
            }

            // Rule 3: One rating per user
            bool alreadyRated = await _context.Ratings.AnyAsync(r => r.TripId == tripId && r.ReviewerId == currentUser.Id);
            if (alreadyRated)
            {
                TempData["Error"] = "You have already rated this trip.";
                return RedirectToAction("Details", "Trips", new { id = tripId });
            }

            // Rule 4: Driver cannot rate own trip
            if (trip.UserId == currentUser.Id)
            {
                TempData["Error"] = "Drivers cannot rate their own trips.";
                return RedirectToAction("Details", "Trips", new { id = tripId });
            }

            return View(new Rating { TripId = tripId });
        }

        // POST: Ratings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TripId,Score,Comment")] Rating rating)
        {
            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == User.Identity!.Name);
            if (currentUser == null) return Unauthorized();

            var trip = await _context.Trips.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == rating.TripId);
            if (trip == null) return NotFound();

            if (!ModelState.IsValid) return View(rating);

            rating.UserId = trip.UserId;        
            rating.ReviewerId = currentUser.Id; 
            rating.CreatedAt = DateTime.Now;

            _context.Ratings.Add(rating);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Благодарим за оценката!";
            return RedirectToAction("Details", "Trips", new { id = rating.TripId });
        }





        // GET: Ratings/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var rating = await _context.Ratings.FindAsync(id);
            if (rating == null) return NotFound();

            return View(rating);
        }

        // POST: Ratings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Score,Comment,CreatedAt,UserId,TripId")] Rating rating)
        {
            if (id != rating.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(rating);

            try
            {
                _context.Update(rating);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RatingExists(rating.Id))
                    return NotFound();
                throw;
            }

            return RedirectToAction("Index");
        }

        // GET: Ratings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var rating = await _context.Ratings
                .Include(r => r.Trip)
                .Include(r => r.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (rating == null)
                return NotFound();

            return View(rating);
        }

        // POST: Ratings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rating = await _context.Ratings.FindAsync(id);
            if (rating != null)
                _context.Ratings.Remove(rating);

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        private bool RatingExists(int id)
        {
            return _context.Ratings.Any(e => e.Id == id);
        }
    }
}
