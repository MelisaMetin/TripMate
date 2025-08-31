using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripMate.Data;
using TripMate.Enums;
using TripMate.Models;

namespace TripMate.Controllers
{
    [Authorize]
    public class ProfilesController : Controller
    {
        private readonly UserManager<ApplicationUser> _users;
        private readonly IWebHostEnvironment _env;
        private readonly ApplicationDbContext _context;   

        public ProfilesController(
            UserManager<ApplicationUser> users,
            IWebHostEnvironment env,
            ApplicationDbContext context)                
        {
            _users = users;
            _env = env;
            _context = context;                          
        }

        public class ProfileDetailsVm
        {
            public ApplicationUser User { get; set; } = default!;
            public List<RatingVm> RecentRatings { get; set; } = new();
        }
        public class RatingVm
        {
            public int Score { get; set; }
            public string? Comment { get; set; }
            public DateTime CreatedAt { get; set; }
            public string? ReviewerName { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> Me([FromServices] ApplicationDbContext db)
        {
            var me = await _users.GetUserAsync(User);
            if (me == null) return Challenge();
            return RedirectToAction(nameof(Details), new { id = me.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var me = await _users.GetUserAsync(User);
            return View(me);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            string? firstName,
            string? lastName,
            string? bio,
            string? phoneNumber,
            IFormFile? photo,
            bool? prefAllowsSmoking,
            bool? prefAllowsPets,
            bool? prefAllowsEating,
            bool? prefAllowsMusic,
            bool? prefAirConditioning,
            TripTalkativeness? prefTalkativeness,
            TripPickupFlexibility? prefPickupFlexibility,
            TripMaxLuggageSize? prefMaxLuggageSize,
            TripPaymentMethods prefPaymentMethods,
            string? carMake,
            string? carModel,
            int? carYear,
            string? carColor,
            string? carPlate)
        {
            var me = await _users.GetUserAsync(User);
            if (me == null) return Challenge();

            me.FirstName = firstName;
            me.LastName = lastName;
            me.Bio = bio;

            if (!string.IsNullOrWhiteSpace(phoneNumber) && !phoneNumber.Trim().StartsWith("+"))
                ModelState.AddModelError("phoneNumber", "Телефонът трябва да е във формат E.164 (напр. +359888123456).");

            if (!ModelState.IsValid) return View(me);

            if ((phoneNumber ?? "") != (me.PhoneNumber ?? ""))
            {
                await _users.SetPhoneNumberAsync(me, phoneNumber ?? "");
                me.PhoneNumberConfirmed = false;
            }

            me.PrefAllowsSmoking = prefAllowsSmoking;
            me.PrefAllowsPets = prefAllowsPets;
            me.PrefAllowsEating = prefAllowsEating;
            me.PrefAllowsMusic = prefAllowsMusic;
            me.PrefAirConditioning = prefAirConditioning;
            me.PrefTalkativeness = prefTalkativeness;
            me.PrefPickupFlexibility = prefPickupFlexibility;
            me.PrefMaxLuggageSize = prefMaxLuggageSize;
            me.PrefPaymentMethods = prefPaymentMethods;

            me.CarMake = string.IsNullOrWhiteSpace(carMake) ? null : carMake.Trim();
            me.CarModel = string.IsNullOrWhiteSpace(carModel) ? null : carModel.Trim();
            me.CarColor = string.IsNullOrWhiteSpace(carColor) ? null : carColor.Trim();
            me.CarPlate = string.IsNullOrWhiteSpace(carPlate) ? null : carPlate.Trim()?.ToUpperInvariant();
            if (carYear.HasValue)
            {
                var maxYear = DateTime.Now.Year + 1;
                if (carYear < 1980 || carYear > maxYear)
                {
                    ModelState.AddModelError("carYear", $"Годината трябва да е между 1980 и {maxYear}.");
                    return View(me);
                }
                me.CarYear = carYear;
            }
            else
            {
                me.CarYear = null;
            }

            if (photo is { Length: > 0 })
            {
                var allowed = new[] { "image/jpeg", "image/png", "image/webp" };
                if (!allowed.Contains(photo.ContentType))
                {
                    ModelState.AddModelError("photo", "Моля, качете JPG/PNG/WebP изображение.");
                    return View(me);
                }
                if (photo.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("photo", "Снимката трябва да е до 2 MB.");
                    return View(me);
                }

                var uploads = Path.Combine(_env.WebRootPath, "uploads", "avatars");
                Directory.CreateDirectory(uploads);
                var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
                var fileName = $"{me.Id}{ext}";
                var path = Path.Combine(uploads, fileName);

                await using var fs = System.IO.File.Create(path);
                await photo.CopyToAsync(fs);

                me.ProfilePictureUrl = $"/uploads/avatars/{fileName}";
            }

            if (string.IsNullOrWhiteSpace(me.ProfilePictureUrl))
            {
                ModelState.AddModelError("photo", "Добавете снимка на профила за сигурност.");
                return View(me);
            }

            await _users.UpdateAsync(me);
            TempData["Ok"] = "Профилът е обновен.";
            return RedirectToAction(nameof(Me));
        }

        [AllowAnonymous]
        [HttpGet("/Profile/{id}")]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var user = await _context.Users
                .Include(u => u.Ratings)   
                .Include(u => u.Trips)
                .Include(u => u.Bookings)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return NotFound();

            var recentRatings = await _context.Ratings
                .AsNoTracking()
                .Where(r => r.UserId == id)
                .OrderByDescending(r => r.CreatedAt)
                .Include(r => r.Reviewer)  
                .Include(r => r.Trip)      
                .Select(r => new ProfilesController.RatingVm
                {
                    Score = r.Score,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    ReviewerName = ((r.Reviewer!.FirstName ?? "") + " " + (r.Reviewer!.LastName ?? "")).Trim()
                })
                .ToListAsync();

            var vm = new ProfilesController.ProfileDetailsVm
            {
                User = user,
                RecentRatings = recentRatings
            };

            return View(vm);
        }


    }
}