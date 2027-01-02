using System;
using System.Collections.Generic;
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
                try { return DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("HH:mm"); }
                catch { return ""; }
            }
        }
    }

    public class StorySlide
    {
        public string Id { get; set; }
        public string AuthorPin { get; set; }
        public string AuthorName { get; set; }
        public string AvatarUrl { get; set; }
        public string Caption { get; set; }
        public string ImageUrl { get; set; }
        public string VideoUrl { get; set; }
        public string AudioUrl { get; set; }
        public Visibility HasAudio => !string.IsNullOrEmpty(AudioUrl) ? Visibility.Visible : Visibility.Collapsed;
        public Uri AudioSourceUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(AudioUrl)) return null;
                try { return new Uri(AudioUrl); } catch { return null; }
            }
        }
        public Brush CardBackground { get; set; }
        public long Timestamp { get; set; }
        public string TimeText
        {
            get
            {
                if (Timestamp <= 0) return "";
                try { return DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("HH:mm"); }
                catch { return ""; }
            }
        }
    }

    public class StoryItem
    {
        public string StoryId { get; set; }
        public string AuthorPin { get; set; }
        public string AuthorName { get; set; }
        public string DisplayTitle { get; set; }
        public string Caption { get; set; }
        public string MediaUrl { get; set; }
        public string VideoUrl { get; set; }
        public long Timestamp { get; set; }
        public Brush CardBackground { get; set; }
        public ImageSource PreviewImage { get; set; }
        public ImageSource AvatarSource { get; set; }
        public string Initial => string.IsNullOrEmpty(AuthorName) ? "S" : AuthorName.Substring(0, 1).ToUpperInvariant();
        public Visibility HasImage => PreviewImage != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasAvatarFallback => (PreviewImage == null && AvatarSource != null) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasTextOnly => PreviewImage == null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility IsVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
        public List<StorySlide> Slides { get; set; } = new List<StorySlide>();
    }

    public class PollOptionView
    {
        public string MessageId { get; set; }
        public int OptionIndex { get; set; }
        public string Text { get; set; }
        public int Votes { get; set; }
        public int Percent { get; set; }
        public bool IsVotedByMe { get; set; }
        public string PercentLabel => Percent + "%";
        public string VotesLabel => Votes + " suara";
        public string CheckLabel => IsVotedByMe ? "✓ " : "○ ";
        public Brush BarBackground => IsVotedByMe
            ? new SolidColorBrush(Color.FromArgb(255, 14, 116, 144))
            : new SolidColorBrush(Color.FromArgb(255, 30, 58, 95));
    }

    public class MessageItem
    {
        public string Id { get; set; }
        public string SenderPin { get; set; }
        public string SenderName { get; set; }
        public string Text { get; set; }
        public string ImageUrl { get; set; }
        public string VideoUrl { get; set; }
        public string AudioUrl { get; set; }
        public Visibility HasAudio => !string.IsNullOrEmpty(AudioUrl) ? Visibility.Visible : Visibility.Collapsed;
        public Uri AudioSourceUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(AudioUrl)) return null;
                try { return new Uri(AudioUrl); } catch { return null; }
            }
        }
        public ImageSource ImageSource { get; set; }
        public Visibility HasImage => ImageSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasText => (!IsPoll && !string.IsNullOrWhiteSpace(Text)) ? Visibility.Visible : Visibility.Collapsed;
        public bool AutoPlayVideo { get; set; } = true;
        public Visibility HasVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ShowInlineVideo => (!string.IsNullOrEmpty(VideoUrl) && AutoPlayVideo) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ShowVideoButton => (!string.IsNullOrEmpty(VideoUrl) && !AutoPlayVideo) ? Visibility.Visible : Visibility.Collapsed;
        public Uri VideoSourceUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(VideoUrl)) return null;
                try { return new Uri(VideoUrl); } catch { return null; }
            }
        }
        public bool IsPoll { get; set; }
        public Visibility PollVisibility => IsPoll ? Visibility.Visible : Visibility.Collapsed;
        public string PollQuestion { get; set; }
        public string PollFooter { get; set; }
        public string ReplyPreview { get; set; }
        public Visibility HasReply => !string.IsNullOrEmpty(ReplyPreview) ? Visibility.Visible : Visibility.Collapsed;
        public string ReactionsText { get; set; }
        public Visibility HasReactions => !string.IsNullOrEmpty(ReactionsText) ? Visibility.Visible : Visibility.Collapsed;
        public List<PollOptionView> PollOptions { get; set; } = new List<PollOptionView>();
        public long Timestamp { get; set; }
        public bool IsMine { get; set; }
        public string ReceiptStatus { get; set; } = ""; // "pending", "sent", "delivered", "read"
        public Visibility HasReceipt => IsMine ? Visibility.Visible : Visibility.Collapsed;
        public string ReceiptLabel
        {
            get
            {
                if (!IsMine) return "";
                if (ReceiptStatus == "read") return "R";
                if (ReceiptStatus == "delivered") return "D";
                return "●";
            }
        }
        public Brush ReceiptBackground
        {
            get
            {
                if (ReceiptStatus == "read") return new SolidColorBrush(Color.FromArgb(255, 14, 165, 233)); // cyan R
                if (ReceiptStatus == "delivered") return new SolidColorBrush(Color.FromArgb(255, 71, 85, 105)); // gray D
                if (ReceiptStatus == "sent") return new SolidColorBrush(Color.FromArgb(255, 234, 179, 8)); // kuning menunggu dibaca
                return new SolidColorBrush(Color.FromArgb(255, 15, 23, 42)); // titik hitam pending
            }
        }
        public Brush ReceiptForeground
        {
            get
            {
                if (ReceiptStatus == "sent") return new SolidColorBrush(Color.FromArgb(255, 15, 23, 42));
                if (ReceiptStatus == "pending") return new SolidColorBrush(Color.FromArgb(255, 226, 232, 240));
                return new SolidColorBrush(Colors.White);
            }
        }
        public bool IsPing => !string.IsNullOrEmpty(Text) && Text.Trim().ToUpperInvariant().StartsWith("PING");

        public HorizontalAlignment Alignment => IsMine ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        public Brush BubbleBackground
        {
            get
            {
                if (IsPoll) return new SolidColorBrush(Color.FromArgb(255, 15, 76, 129));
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
                try { return DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("HH:mm"); }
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
        public bool AutoPlayVideo { get; set; } = true;
        public ImageSource AvatarSource { get; set; }
        public ImageSource MediaSource { get; set; }
        public Visibility HasAvatar => AvatarSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NoAvatar => AvatarSource == null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasText => !string.IsNullOrWhiteSpace(Text) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasImage => MediaSource != null ? Visibility.Visible : Visibility.Collapsed;
        public Visibility HasVideo => !string.IsNullOrEmpty(VideoUrl) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ShowInlineVideo => (!string.IsNullOrEmpty(VideoUrl) && AutoPlayVideo) ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ShowVideoButton => (!string.IsNullOrEmpty(VideoUrl) && !AutoPlayVideo) ? Visibility.Visible : Visibility.Collapsed;
        public Uri VideoSourceUri
        {
            get
            {
                if (string.IsNullOrWhiteSpace(VideoUrl)) return null;
                try { return new Uri(VideoUrl); } catch { return null; }
            }
        }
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
                try { return DateTimeOffset.FromUnixTimeMilliseconds(Timestamp).ToLocalTime().ToString("dd MMM HH:mm"); }
                catch { return ""; }
            }
        }
    }

    public class StationTile
    {
        public string Label { get; set; }
        public string IconGlyph { get; set; }
        public string SvgData { get; set; }
        public Brush CircleColor { get; set; }
        public string ActionKey { get; set; }
    }
}
