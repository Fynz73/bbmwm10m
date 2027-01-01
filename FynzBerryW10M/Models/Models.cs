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
        public ImageSource AvatarSource { get; set; }
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoAvatar => AvatarSource == null ? Visibility.Visible : Visibility.Collapsed;
        public string Initial => string.IsNullOrEmpty(Title) ? "F" : Title.Substring(0, 1).ToUpperInvariant();
        public string Subtitle => string.IsNullOrEmpty(LastMessage) ? "Belum ada pesan" : LastMessage;
        public string TimeText
        {
            get
            {
                if (Timestamp <= 0) return "";
                try { return System.DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("HH:mm"); }
                catch { return ""; }
            }
        }
    }

    public class StoryItem
    {
        public string AuthorPin { get; set; }
        public string AuthorName { get; set; }
        public string DisplayTitle { get; set; }
        public string Caption { get; set; }
        public string MediaUrl { get; set; }
        public string VideoUrl { get; set; }
        public Brush CardBackground { get; set; }
        public ImageSource PreviewImage { get; set; }
        public Visibility HasImage => PreviewImage != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasTextOnly => PreviewImage == null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility IsVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
    }

    public class MessageItem
    {
        public string Id { get; set; }
        public string SenderPin { get; set; }
        public string SenderName { get; set; }
        public string Text { get; set; }
        public string ImageUrl { get; set; }
        public string VideoUrl { get; set; }
        public ImageSource ImageSource { get; set; }
        public Visibility HasImage => ImageSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasText => !string.IsNullOrWhiteSpace(Text) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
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
                try { return System.DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("HH:mm"); }
                catch { return ""; }
            }
        }
    }

    public class ContactItem
    {
        public string Pin { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public ImageSource AvatarSource { get; set; }
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoAvatar => AvatarSource == null ? Visibility.Visible : Visibility.Collapsed;
        public string Initial => string.IsNullOrEmpty(Name) ? "C" : Name.Substring(0, 1).ToUpperInvariant();
    }

    public class GroupChannelItem
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsChannel { get; set; }
        public ImageSource AvatarSource { get; set; }
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoAvatar => AvatarSource == null ? Visibility.Visible : Visibility.Collapsed;
        public string Initial => string.IsNullOrEmpty(Name) ? (IsChannel ? "C" : "G") : Name.Substring(0, 1).ToUpperInvariant();
        public string TagLabel => IsChannel ? "Channel" : "Grup";
    }

    public class FeedItem
    {
        public string Id { get; set; }
        public string AuthorName { get; set; }
        public string AuthorPin { get; set; }
        public string Text { get; set; }
        public string ImageUrl { get; set; }
        public string VideoUrl { get; set; }
        public ImageSource AvatarSource { get; set; }
        public ImageSource MediaSource { get; set; }
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoAvatar => AvatarSource == null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasText => !string.IsNullOrWhiteSpace(Text) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasImage => MediaSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
        public int Likes { get; set; }
        public int Comments { get; set; }
        public long Timestamp { get; set; }
        public string Initial => string.IsNullOrEmpty(AuthorName) ? "F" : AuthorName.Substring(0, 1).ToUpperInvariant();
        public string LikesLabel => "♥ " + Likes;
        public string CommentsLabel => "💬 " + Comments;
        public string TimeText
        {
            get
            {
                if (Timestamp <= 0) return "";
                try { return System.DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("dd MMM HH:mm"); }
                catch { return ""; }
            }
        }
    }
}
