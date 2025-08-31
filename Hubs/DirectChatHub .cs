using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using System.Text.RegularExpressions;
using TripMate.Data;
using Microsoft.EntityFrameworkCore;          
using TripMate.Models;                        

[Authorize]
public class DirectChatHub : Hub
{
    private readonly ApplicationDbContext _db;
    public DirectChatHub(ApplicationDbContext db) { _db = db; }

    private static string PairKey(int tripId, string a, string b)
        => $"dm-{tripId}-{(string.CompareOrdinal(a, b) < 0 ? $"{a}-{b}" : $"{b}-{a}")}";
    private string? Me() => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public override async Task OnConnectedAsync()
    {
        var me = Me();
        if (!string.IsNullOrEmpty(me))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{me}");
        await base.OnConnectedAsync();
    }
    public async Task Join(int tripId, string otherUserId)
    {
        var me = Me() ?? throw new HubException("Unauthorized");
        await Groups.AddToGroupAsync(Context.ConnectionId, PairKey(tripId, me, otherUserId));
    }

    public async Task JoinUser()
    {
        var me = Me();
        if (me != null)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{me}");
    }

    public record ChatDto(int Id, string UserName, string Text, DateTime At, string UserId);

    public async Task<ChatDto[]> Load(int tripId, string otherUserId, int take = 50)
    {
        var me = Me() ?? throw new HubException("Unauthorized");

        var msgs = await _db.Messages
            .Where(m => m.TripId == tripId &&
                   ((m.SenderId == me && m.ReceiverId == otherUserId) ||
                    (m.SenderId == otherUserId && m.ReceiverId == me)))
            .OrderByDescending(m => m.Id).Take(take)
            .OrderBy(m => m.Id)
            .Select(m => new ChatDto(m.Id, m.Sender!.UserName!, m.Content, m.SentAt, m.SenderId))
            .ToListAsync();

        return msgs.ToArray();
    }


    public async Task Send(int tripId, string otherUserId, string text)
    {
        var me = Me(); var myName = Context.User?.Identity?.Name ?? "Потребител";
        text = (text ?? "").Trim();
        if (me is null || string.IsNullOrEmpty(text)) return;

        var msg = new Message { TripId = tripId, SenderId = me, ReceiverId = otherUserId, Content = text, SentAt = DateTime.Now, IsRead = false };
        _db.Messages.Add(msg);
        await _db.SaveChangesAsync();

        await Clients.Group(PairKey(tripId, me, otherUserId)).SendAsync("Receive", new
        {
            id = msg.Id,
            userName = myName,
            userId = me,
            text,
            at = msg.SentAt,
            tripId
        });

        await Clients.Group($"user-{otherUserId}").SendAsync("NewDM", new
        {
            tripId,
            fromUserId = me,
            fromUserName = myName,
            text,
            at = msg.SentAt
        });
    }
}