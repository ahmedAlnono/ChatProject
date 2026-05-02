// Services/Interfaces/ICallManager.cs
namespace ChatApi.Services.Interfaces
{
    public enum CallType
    {
        Audio,
        Video
    }

    public class CallInfo
    {
        public string CallId { get; set; } = "";
        public int CallerId { get; set; }
        public int RecipientId { get; set; }
        public CallType CallType { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? AcceptTime { get; set; }
        public DateTime? EndTime { get; set; }
        public bool IsActive { get; set; }
    }

    public interface ICallManager
    {
        Task CreateCall(string callId, int callerId, int recipientId, CallType callType);
        Task<CallInfo> GetCall(string callId);
        Task AcceptCall(string callId);
        Task EndCall(string callId);
        Task<bool> IsUserInCall(int userId);
        Task<List<CallInfo>> GetUserActiveCalls(int userId);
    }
}