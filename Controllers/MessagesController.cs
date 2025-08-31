using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripMate.Data;
using TripMate.Models;
using TripMate.Services;
using Microsoft.AspNetCore.SignalR;
using TripMate.Hubs;
using TripMate.ViewModels.Messages;

namespace TripMate.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IHubContext<NotificationsHub> _notif;  

        public MessagesController(ApplicationDbContext context, IEmailService emailService,
                                  IHubContext<NotificationsHub> notif)
        {
            _context = context;
            _emailService = emailService;
            _notif = notif;                                       
        }

        public IActionResult PromptChat()
        {
            ViewBag.PromptMessage = TempData["PromptMessage"];
            ViewBag.DriverId = TempData["DriverId"];
            ViewBag.TripId = TempData["TripId"];

            if (ViewBag.DriverId == null || ViewBag.TripId == null)
                return RedirectToAction("Index", "Trips"); 

            return View();
        }


        // GET: Messages
        public async Task<IActionResult> Index(string? userId)
        {
            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == User.Identity!.Name);
            if (currentUser == null) return Unauthorized();

            var all = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == currentUser.Id || m.ReceiverId == currentUser.Id)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            var threads = all
                .GroupBy(m => m.SenderId == currentUser.Id ? m.ReceiverId : m.SenderId)
                .Select(g =>
                {
                    var last = g.OrderByDescending(x => x.SentAt).First();
                    var peer = last.SenderId == currentUser.Id ? last.Receiver! : last.Sender!;
                    var unread = g.Count(x => x.ReceiverId == currentUser.Id && !x.IsRead);

                    return new ThreadVM
                    {
                        UserId = peer.Id,
                        UserName = peer.UserName ?? "Потребител",
                        AvatarUrl = string.IsNullOrWhiteSpace(peer.ProfilePictureUrl) ? "/images/default-avatar.png" : peer.ProfilePictureUrl,
                        LastSnippet = (last.Content?.Length ?? 0) > 60 ? last.Content.Substring(0, 60) + "…" : (last.Content ?? ""),
                        LastAt = last.SentAt,
                        Unread = unread
                    };
                })
                .OrderByDescending(t => t.LastAt)
                .ToList();

            var openId = userId ?? threads.FirstOrDefault()?.UserId;

            var vm = new MessagesPageVM
            {
                OpenUserId = openId,
                OpenUserName = null,
                OpenUserAvatar = null,
                Threads = threads,
                Messages = new List<MessageVM>()
            };

            if (!string.IsNullOrWhiteSpace(openId))
            {
                var peer = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == openId);
                if (peer != null)
                {
                    vm.OpenUserName = peer.UserName ?? "Потребител";
                    vm.OpenUserAvatar = string.IsNullOrWhiteSpace(peer.ProfilePictureUrl) ? "/images/default-avatar.png" : peer.ProfilePictureUrl;
                }

                var unreadForThisThread = await _context.Messages
                    .Where(m => m.SenderId == openId && m.ReceiverId == currentUser.Id && !m.IsRead)
                    .ToListAsync();

                if (unreadForThisThread.Count > 0)
                {
                    unreadForThisThread.ForEach(m => m.IsRead = true);
                    await _context.SaveChangesAsync();
                }
            }

            return View(vm);
        }


        // GET: Messages/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var message = await _context.Messages
                .Include(m => m.Receiver)
                .Include(m => m.Sender)
                .Include(m => m.Trip)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (message == null) return NotFound();

            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
            if (message.SenderId != currentUser?.Id && message.ReceiverId != currentUser?.Id)
                return Forbid();

            if (message.ReceiverId == currentUser.Id && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(message);
        }

        // GET: Messages/Create?receiverId=123&tripId=4
        public async Task<IActionResult> Create(string receiverId, int tripId)
        {
            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
            if (currentUser == null) return Unauthorized();

            var trip = await _context.Trips.FindAsync(tripId);
            if (trip == null) return NotFound();

            var message = new Message
            {
                ReceiverId = receiverId,
                TripId = tripId
            };

            return View(message);
        }


        // POST: Messages/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ReceiverId,TripId,Content")] Message message)
        {
            var currentUser = await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == User.Identity!.Name);
            if (currentUser == null) return Unauthorized();

            if (!ModelState.IsValid) return View(message);

            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .FirstOrDefaultAsync(t => t.Id == message.TripId);
            if (trip == null) return NotFound();

            var receiver = await _context.Users.FindAsync(message.ReceiverId);
            if (receiver == null) return NotFound();

            var meId = currentUser.Id;
            var receiverIsPassenger = trip.Bookings?.Any(b => b.UserId == receiver.Id && b.Status != TripMate.Enums.BookingStatus.Cancelled) == true;
            var meIsPassenger = trip.Bookings?.Any(b => b.UserId == meId && b.Status != TripMate.Enums.BookingStatus.Cancelled) == true;

            var pairAllowed =
                (trip.UserId == meId && receiverIsPassenger) ||      
                (trip.UserId == receiver.Id && meIsPassenger);       
            if (!pairAllowed) return Forbid();

            message.SenderId = meId;
            message.SentAt = DateTime.Now;
            message.IsRead = false;

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(receiver.Email))
            {
                await _emailService.SendEmailAsync(
                    receiver.Email,
                    "You have a new message on TripMate",
                    $"{currentUser.FirstName ?? currentUser.UserName} sent you a message about your trip.\n\nMessage: {message.Content}"
                );
            }

            await _notif.Clients.Group($"user-{receiver.Id}").SendAsync("Notify", new
            {
                title = "Ново съобщение",
                message = $"{(currentUser.UserName ?? "Потребител")}: {message.Content}",
                url = (string?)null,
                chat = new
                {
                    tripId = message.TripId,
                    userId = message.SenderId,
                    userName = currentUser.UserName ?? "Потребител",
                    tripInfo = $"{trip.FromCity} → {trip.ToCity}"
                }
            });

            TempData["Success"] = "Message sent!";

            return RedirectToAction(nameof(Index), new { userId = receiver.Id });
        }


        // MessagesController.cs
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> WithUser(string receiverId, int tripId)
        {
            var meId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (meId == null) return Unauthorized();

            var trip = await _context.Trips
                .Include(t => t.User)        
                .Include(t => t.Bookings)    
                .FirstOrDefaultAsync(t => t.Id == tripId);
            if (trip == null) return NotFound();

            var pairAllowed =
                (trip.UserId == meId && trip.Bookings.Any(b => b.UserId == receiverId && b.Status != TripMate.Enums.BookingStatus.Cancelled)) ||
                (trip.UserId == receiverId && trip.Bookings.Any(b => b.UserId == meId && b.Status != TripMate.Enums.BookingStatus.Cancelled));

            if (!pairAllowed) return Forbid();

            var peerName = await _context.Users
                .Where(u => u.Id == receiverId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync() ?? "Потребител";

            ViewBag.Trip = trip;                 
            ViewBag.PeerId = receiverId;        
            ViewBag.PeerName = peerName;        

            return View("WithUserChat");
        }




        // POST: Messages/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var message = await _context.Messages.FindAsync(id);
            if (message == null) return NotFound();

            var currentUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity.Name);
            if (message.SenderId != currentUser?.Id)
                return Forbid();

            _context.Messages.Remove(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message deleted.";
            return RedirectToAction(nameof(Index));
        }

        private bool MessageExists(int id)
        {
            return _context.Messages.Any(e => e.Id == id);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> EligibleTrip(string receiverId)
        {
            var meId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (meId == null) return Unauthorized();

            var trip = await _context.Trips
                .Include(t => t.Bookings)
                .OrderByDescending(t => t.DepartureDateTime)
                .FirstOrDefaultAsync(t =>
                    (t.UserId == meId && t.Bookings.Any(b => b.UserId == receiverId && b.Status != TripMate.Enums.BookingStatus.Cancelled)) ||
                    (t.UserId == receiverId && t.Bookings.Any(b => b.UserId == meId && b.Status != TripMate.Enums.BookingStatus.Cancelled))
                );

            return Json(new { tripId = trip?.Id });
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Thread(string receiverId, int tripId, int take = 50)
        {
            var meId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (meId == null) return Unauthorized();

            var ok = await _context.Trips
                .Include(t => t.Bookings)
                .AnyAsync(t => t.Id == tripId &&
                    ((t.UserId == meId && t.Bookings.Any(b => b.UserId == receiverId && b.Status != TripMate.Enums.BookingStatus.Cancelled)) ||
                     (t.UserId == receiverId && t.Bookings.Any(b => b.UserId == meId && b.Status != TripMate.Enums.BookingStatus.Cancelled))));
            if (!ok) return Forbid();

            var items = await _context.Messages
                .Where(m => m.TripId == tripId &&
                       ((m.SenderId == meId && m.ReceiverId == receiverId) ||
                        (m.SenderId == receiverId && m.ReceiverId == meId)))
                .OrderByDescending(m => m.Id).Take(take)
                .OrderBy(m => m.Id)
                .Select(m => new {
                    userId = m.SenderId,
                    text = m.Content,
                    at = m.SentAt
                })
                .ToListAsync();

            var unread = await _context.Messages
                .Where(m => m.TripId == tripId && m.SenderId == receiverId && m.ReceiverId == meId && !m.IsRead)
                .ToListAsync();
            if (unread.Count > 0) { unread.ForEach(x => x.IsRead = true); await _context.SaveChangesAsync(); }

            return Json(items);
        }

    }
}
