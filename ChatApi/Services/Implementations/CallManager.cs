// Services/Implementations/CallManager.cs
using System.Collections.Concurrent;
using ChatApi.Services.Interfaces;

namespace ChatApi.Services.Implementations
{
    public class CallManager(ILogger<CallManager> logger) : ICallManager
    {
        private readonly ConcurrentDictionary<string, CallInfo> _calls = new();
        private readonly ConcurrentDictionary<int, string> _userActiveCalls = new();
        public Task CreateCall(string callId, int callerId, int recipientId, CallType callType)
        {
            var call = new CallInfo
            {
                CallId = callId,
                CallerId = callerId,
                RecipientId = recipientId,
                CallType = callType,
                StartTime = DateTime.UtcNow,
                IsActive = true
            };

            _calls[callId] = call;
            _userActiveCalls[callerId] = callId;
            _userActiveCalls[recipientId] = callId;

            logger.LogDebug("Call {CallId} created between {Caller} and {Recipient}", callId, callerId, recipientId);
            return Task.CompletedTask;
        }

        public Task<CallInfo> GetCall(string callId)
        {
            _calls.TryGetValue(callId, out var call);
            return Task.FromResult(call);
        }

        public Task AcceptCall(string callId)
        {
            if (_calls.TryGetValue(callId, out var call))
            {
                call.AcceptTime = DateTime.UtcNow;
                logger.LogDebug("Call {CallId} accepted", callId);
            }
            return Task.CompletedTask;
        }

        public Task EndCall(string callId)
        {
            if (_calls.TryRemove(callId, out var call))
            {
                call.EndTime = DateTime.UtcNow;
                call.IsActive = false;
                
                _userActiveCalls.TryRemove(call.CallerId, out _);
                _userActiveCalls.TryRemove(call.RecipientId, out _);
                
                logger.LogDebug("Call {CallId} ended", callId);
            }
            return Task.CompletedTask;
        }

        public Task<bool> IsUserInCall(int userId)
        {
            return Task.FromResult(_userActiveCalls.ContainsKey(userId));
        }

        public Task<List<CallInfo>> GetUserActiveCalls(int userId)
        {
            var calls = new List<CallInfo>();
            if (_userActiveCalls.TryGetValue(userId, out var callId))
            {
                if (_calls.TryGetValue(callId, out var call))
                {
                    calls.Add(call);
                }
            }
            return Task.FromResult(calls);
        }
    }
}