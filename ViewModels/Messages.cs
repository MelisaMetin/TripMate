using System;
using System.Collections.Generic;

namespace TripMate.ViewModels.Messages
{
    public class MessagesPageVM
    {
        public string? OpenUserId { get; set; }
        public string? OpenUserName { get; set; }
        public string? OpenUserAvatar { get; set; }

        public List<MessageVM> Messages { get; set; } = new();
        public List<ThreadVM> Threads { get; set; } = new();
    }

    public class MessageVM
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Body { get; set; } = "";
        public DateTime SentAt { get; set; }
        public bool Mine { get; set; }   
    }

    public class ThreadVM
    {
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string? AvatarUrl { get; set; }

        public string LastSnippet { get; set; } = "";
        public DateTime LastAt { get; set; }
        public int Unread { get; set; } = 0;
    }
}
