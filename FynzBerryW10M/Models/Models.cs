using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace FynzBerryW10M.Models
{
    public class ChatItem
    {
        public string ChatId { get; set; }
        public string Title { get; set; }
        public string LastMessage { get; set; }
        public string PeerPin { get; set; }
        public bool IsGroup { get; set; }
        public long Timestamp { get; set; }
        public string Initial => string.IsNullOrEmpty(Title) ? "F" : Title.Substring(0, 1).ToUpperInvariant();
        public string Subtitle => string.IsNullOrEmpty(LastMessage) ? "Belum ada pesan" : LastMessage;
    }

    public class MessageItem
    {
        public string Id { get; set; }
        public string SenderPin { get; set; }
        public string SenderName { get; set; }
        public string Text { get; set; }
        public long Timestamp { get; set; }
        public bool IsMine { get; set; }
        public bool IsPing => !string.IsNullOrEmpty(Text) && Text.Trim().ToUpperInvariant().StartsWith("PING");

        public HorizontalAlignment Alignment => IsMine ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        public Brush BubbleBackground
        {
            get
            {
                if (IsPing) return new SolidColorBrush(Color.FromArgb(255, 185, 28, 28));
                if (IsMine) return new SolidColorBrush(Color.FromArgb(255, 0, 137, 201));
                return new SolidColorBrush(Color.FromArgb(255, 28, 37, 46));
            }
        }
        public string TimeText
        {
            get
            {
                if (Timestamp <= 0) return "";
                try
                {
                    var dt = System.DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime();
                    return dt.ToString("HH:mm");
                }
                catch { return ""; }
            }
        }
    }

    public class ContactItem
    {
        public string Pin { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string Initial => string.IsNullOrEmpty(Name) ? "C" : Name.Substring(0, 1).ToUpperInvariant();
    }

    public class FeedItem
    {
        public string Id { get; set; }
        public string AuthorName { get; set; }
        public string AuthorPin { get; set; }
        public string Text { get; set; }
        public int Likes { get; set; }
        public long Timestamp { get; set; }
        public string LikesLabel => "♥ " + Likes;
    }
}
