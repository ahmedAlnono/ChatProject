// Models/Enums.cs
namespace ChatApi.Models
{
    public enum MessageType
    {
        Text = 0,
        Image = 1,
        Video = 2,
        Audio = 3,
        File = 4,
        System = 5,
        Location = 6,
        Contact = 7
    }

    public enum MessageStatus
    {
        Sent = 0,
        Delivered = 1,
        Read = 2,
        Failed = 3
    }

    public enum GroupMemberRole
    {
        Member = 0,
        Moderator = 1,
        Admin = 2
    }

    public enum FileType
    {
        Image,
        Video,
        Audio,
        Document,
        Other
    }
}