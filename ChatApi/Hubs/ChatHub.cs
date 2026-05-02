// Hubs/ChatHub.cs
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using ChatApi.Services.Interfaces;
using ChatApi.Models.DTOs;
using System.Security.Claims;
using ChatApi.Models;

namespace ChatApi.Hubs
{
    [Authorize]
    public class ChatHub(
        IConnectionManager connectionManager,
        IUserService userService,
        IMessageService messageService,
        IChatService chatService,
        // ICacheService cacheService,
        ILogger<ChatHub> logger,
        ICallManager callManager) : Hub
    {

        public override async Task OnConnectedAsync()
        {
            var userId = GetUserId();
            if (userId.HasValue)
            {
                await connectionManager.AddConnection(userId.Value, Context.ConnectionId);
                await userService.UpdateUserStatusAsync(userId.Value, true);

                // Notify other users that this user is online
                await Clients.All.SendAsync("UserOnline", userId.Value);

                // Join user's personal group
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId.Value}");

                logger.LogInformation("User {UserId} connected with connection {ConnectionId}", userId.Value, Context.ConnectionId);
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = GetUserId();
            if (userId.HasValue)
            {
                await connectionManager.RemoveConnection(userId.Value, Context.ConnectionId);

                var hasConnections = await connectionManager.UserHasActiveConnections(userId.Value);
                if (!hasConnections)
                {
                    await userService.UpdateUserStatusAsync(userId.Value, false);
                    await Clients.All.SendAsync("UserOffline", userId.Value);
                }

                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId.Value}");
                logger.LogInformation("User {UserId} disconnected", userId.Value);
            }

            await base.OnDisconnectedAsync(exception);
        }

        #region User Status Methods

        /// <summary>
        /// Get all online users
        /// </summary>
        public async Task GetOnlineUsers()
        {
            var userId = GetUserId();
            if (!userId.HasValue) return;

            var activeUsers = await connectionManager.GetAllActiveUserIds();
            var onlineUsers = new List<UserPresenceDto>();

            foreach (var activeUserId in activeUsers)
            {
                var presence = await userService.GetUserPresenceAsync(activeUserId);
                if (presence != null)
                {
                    onlineUsers.Add(presence);
                }
            }

            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
            logger.LogDebug("Sent online users list to user {UserId}", userId);
        }

        /// <summary>
        /// Get user presence status
        /// </summary>
        public async Task GetUserStatus(int userId)
        {
            var presence = await userService.GetUserPresenceAsync(userId);
            await Clients.Caller.SendAsync("UserStatus", presence);
        }

        #endregion

        #region Private Messaging Methods

        /// <summary>
        /// Send a private message to another user
        /// </summary>
        public async Task SendPrivateMessage(int recipientId, string content, int? replyToMessageId = null)
        {
            try
            {
                var senderId = GetUserId();
                if (!senderId.HasValue)
                    throw new HubException("User not authenticated");

                // Check if recipient is online
                var isRecipientOnline = await connectionManager.IsUserOnline(recipientId);

                // Get recipient's connections
                var recipientConnections = await connectionManager.GetUserConnections(recipientId);
                // Check if blocked
                var isBlocked = await userService.IsUserBlockedAsync(recipientId, senderId.Value);
                if (isBlocked)
                    throw new HubException("You cannot message this user");

                // Get or create chat
                var chat = await chatService.GetOrCreatePrivateChatAsync(senderId.Value, recipientId);
                // Send message
                var message = await messageService.SendMessageAsync(new SendMessageDto
                {
                    ChatId = chat.Id,
                    SenderId = senderId.Value,
                    Content = content,
                    Type = MessageType.Text,
                    ReplyToMessageId = replyToMessageId
                });

                // Send to sender
                await Clients.Caller.SendAsync("MessageSent", message);

                // Send to recipient
                if (recipientConnections.Any())
                {
                    await SendToUser(recipientId, "ReceivePrivateMessage", new { message, chat });
                }
                else
                {
                    logger.LogWarning("Recipient {RecipientId} has no connections. Message saved for later.", recipientId);
                }

                // Update chat list for both users
                await UpdateUserChatList(senderId.Value);
                await UpdateUserChatList(recipientId);

                logger.LogDebug("Private message sent from {Sender} to {Recipient}", senderId.Value, recipientId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending private message");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }
        /// <summary>
        /// Send a media message in private chat
        /// </summary>
        public async Task SendPrivateMediaMessage(int recipientId, string fileUrl, string fileName, long fileSize, MessageType mediaType, string? caption = null)
        {
            try
            {
                var senderId = GetUserId();
                if (!senderId.HasValue)
                    throw new HubException("User not authenticated");

                var chat = await chatService.GetOrCreatePrivateChatAsync(senderId.Value, recipientId);

                var message = new MessageDto
                {
                    Id = new Random().Next(),
                    ChatId = chat.Id,
                    SenderId = senderId.Value,
                    Content = caption ?? "",
                    Type = mediaType,
                    Status = MessageStatus.Sent,
                    SentAt = DateTime.UtcNow,
                    MediaUrl = fileUrl,
                    MediaFileName = fileName,
                    MediaSize = fileSize
                };

                await Clients.Caller.SendAsync("MessageSent", message);
                await SendToUser(recipientId, "ReceivePrivateMessage", new { message, chat });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending private media message");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }


        /// <summary>
        /// Send typing status (isTyping = true for start, false for stop)
        /// </summary>
        public async Task Typing(int chatId, bool isTyping, bool isGroup = false)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var targetGroup = isGroup ? $"group_{chatId}" : null;

                if (isGroup)
                {
                    await Clients.Group(targetGroup).SendAsync("UserTyping", new
                    {
                        chatId,
                        userId = userId.Value,
                        isTyping
                    });
                }
                else
                {
                    var chat = await chatService.GetChatByIdAsync(chatId, userId.Value);
                    var otherParticipant = chat?.Participants.FirstOrDefault(p => p.Id != userId.Value);

                    if (otherParticipant != null)
                    {
                        await SendToUser(otherParticipant.Id, "UserTyping", new
                        {
                            chatId,
                            userId = userId.Value,
                            isTyping
                        });
                    }
                }

                logger.LogDebug("User {UserId} typing status in chat {ChatId}: {IsTyping}", userId.Value, chatId, isTyping);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending typing status");
            }
        }
        #endregion

        #region Group Messaging Methods

        /// <summary>
        /// Send a message to a group
        /// </summary>
        public async Task SendGroupMessage(int groupId, string content, int? replyToMessageId = null)
        {
            try
            {
                var senderId = GetUserId();
                if (!senderId.HasValue)
                    throw new HubException("User not authenticated");

                // Check if group is muted for user
                var isMuted = await connectionManager.IsGroupMutedForUser(groupId, senderId.Value);
                if (isMuted)
                    throw new HubException("Group is muted");

                // Send message (implement your group message service)
                var message = await SendGroupMessageInternal(groupId, senderId.Value, content, MessageType.Text, replyToMessageId);

                // Send to all group members
                await Clients.Group($"group_{groupId}").SendAsync("ReceiveGroupMessage", new { message, groupId });

                // Update group chat list for all members
                await UpdateGroupChatList(groupId);

                logger.LogDebug("Group message sent to group {GroupId} by user {SenderId}", groupId, senderId.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending group message");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Send a media message to a group
        /// </summary>
        public async Task SendGroupMediaMessage(int groupId, string fileUrl, string fileName, long fileSize, MessageType mediaType, string? caption = null)
        {
            try
            {
                var senderId = GetUserId();
                if (!senderId.HasValue)
                    throw new HubException("User not authenticated");

                var message = await SendGroupMessageInternal(groupId, senderId.Value, caption ?? "", mediaType, null);

                await Clients.Group($"group_{groupId}").SendAsync("ReceiveGroupMessage", new { message, groupId });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending group media message");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        private async Task<MessageDto> SendGroupMessageInternal(int groupId, int senderId, string content, MessageType type, int? replyToMessageId = null)
        {
            // Create group message
            var message = new MessageDto
            {
                Id = new Random().Next(),
                ChatId = groupId,
                SenderId = senderId,
                Content = content,
                Type = type,
                Status = MessageStatus.Sent,
                SentAt = DateTime.UtcNow,
                ReplyToMessageId = replyToMessageId
            };

            return message;
        }

        #endregion

        #region Message Actions Methods

        /// <summary>
        /// Edit a message
        /// </summary>
        public async Task EditMessage(int messageId, string newContent)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var editedMessage = await messageService.EditMessageAsync(messageId, userId.Value, newContent);

                if (editedMessage != null)
                {
                    await Clients.Group($"chat_{editedMessage.ChatId}").SendAsync("MessageEdited", editedMessage);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error editing message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Delete a message
        /// </summary>
        public async Task DeleteGroubeMessage(int messageId, bool forEveryone = true)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var result = await messageService.DeleteMessageAsync(messageId, userId.Value, forEveryone);

                if (result)
                {
                    await Clients.Group($"chat_{messageId}").SendAsync("MessageDeleted", new { messageId, forEveryone });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }
        public async Task DeleteMessage(int messageId, int chatId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var result = await messageService.DeleteMessageAsync(messageId, userId.Value);
                if (result)
                {
                    var chat = await chatService.GetChatByIdAsync(chatId, (int)userId);
                    foreach (var par in chat.Participants)
                    {
                        if (par.IsOnline)
                        {
                            await SendToUser(par.Id, "MessageDeleted", new
                            {
                                messageId,
                                forEveryone = true,
                            });

                            logger.LogInformation("Send message Deleted for user {id}==========", par.Id);
                        }
                    }

                    // await Clients.Group($"chat_{messageId}").SendAsync("MessageDeleted", new { messageId, forEveryone });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Add reaction to a message
        /// </summary>
        public async Task AddReaction(int messageId, string reaction)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var result = await messageService.AddMessageReactionAsync(messageId, userId.Value, reaction);

                if (result)
                {
                    var reactions = await messageService.GetMessageReactionsAsync(messageId);
                    await Clients.Group($"chat_{messageId}").SendAsync("ReactionUpdated", new { messageId, reactions });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error adding reaction to message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Remove reaction from a message
        /// </summary>
        public async Task RemoveReaction(int messageId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var result = await messageService.RemoveMessageReactionAsync(messageId, userId.Value);

                if (result)
                {
                    var reactions = await messageService.GetMessageReactionsAsync(messageId);
                    await Clients.Group($"chat_{messageId}").SendAsync("ReactionUpdated", new { messageId, reactions });
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error removing reaction from message {MessageId}", messageId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Mark messages as read in a chat
        /// </summary>
        public async Task MarkAsRead(int chatId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                await messageService.MarkAllChatMessagesAsReadAsync(chatId, userId.Value);

                // Update unread count for user
                await UpdateUserChatList(userId.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error marking messages as read in chat {ChatId}", chatId);
            }
        }

        #endregion
        // Hubs/ChatHub.cs - Add these methods

        #region Audio/Video Call Methods

        /// <summary>
        /// Initiate an audio call to another user
        /// </summary>
        public async Task<string?> InitiateAudioCall(int recipientId)
        {
            try
            {
                var callerId = GetUserId();
                if (!callerId.HasValue)
                    throw new HubException("User not authenticated");

                // Check if recipient is online
                var isRecipientOnline = await connectionManager.IsUserOnline(recipientId);
                if (!isRecipientOnline)
                {
                    await Clients.Caller.SendAsync("CallError", new { message = "User is offline" });
                    return null;
                }

                // Check if recipient is already in a call
                var isRecipientInCall = await callManager.IsUserInCall(recipientId);
                if (isRecipientInCall)
                {
                    await Clients.Caller.SendAsync("CallError", new { message = "User is already in a call" });
                    return null;
                }

                // Generate unique call ID
                var callId = Guid.NewGuid().ToString();

                // Store call information
                await callManager.CreateCall(callId, callerId.Value, recipientId, CallType.Audio);

                // Notify recipient
                await SendToUser(recipientId, "IncomingAudioCall", new
                {
                    callId,
                    callerId = callerId.Value,
                    callerName = (await userService.GetUserByIdAsync(callerId.Value))?.Username,
                    timestamp = DateTime.UtcNow
                });

                logger.LogInformation("Audio call initiated from {Caller} to {Recipient}", callerId.Value, recipientId);
                return callId;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error initiating audio call");
                await Clients.Caller.SendAsync("CallError", new { message = ex.Message });
                return null;
            }
        }

        /// <summary>
        /// Accept an incoming call
        /// </summary>
        public async Task AcceptCall(string callId, object callData)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var call = await callManager.GetCall(callId);
                if (call == null || call.RecipientId != userId.Value)
                {
                    await Clients.Caller.SendAsync("CallError", new { message = "Invalid call" });
                    return;
                }

                await callManager.AcceptCall(callId);

                // Notify caller that call was accepted
                await SendToUser(call.CallerId, "CallAccepted", new
                {
                    callId,
                    recipientId = userId.Value,
                    recipientName = (await userService.GetUserByIdAsync(userId.Value))?.Username,
                    callData
                });

                // Send WebRTC offer/answer signal
                await SendToUser(call.CallerId, "StartCall", new
                {
                    callId,
                    callType = call.CallType,
                    timestamp = DateTime.UtcNow
                });

                logger.LogInformation("Call {CallId} accepted by {UserId}", callId, userId.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error accepting call");
                await Clients.Caller.SendAsync("CallError", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Reject an incoming call
        /// </summary>
        public async Task RejectCall(string callId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var call = await callManager.GetCall(callId);
                if (call == null)
                    return;

                await callManager.EndCall(callId);

                // Notify caller that call was rejected
                await SendToUser(call.CallerId, "CallRejected", new
                {
                    callId,
                    recipientId = userId.Value,
                    reason = "User rejected the call"
                });

                logger.LogInformation("Call {CallId} rejected by {UserId}", callId, userId.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error rejecting call");
                await Clients.Caller.SendAsync("CallError", new { message = ex.Message });
            }
        }

        /// <summary>
        /// End an ongoing call
        /// </summary>
        public async Task EndCall(string callId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var call = await callManager.GetCall(callId);
                if (call == null)
                    return;

                await callManager.EndCall(callId);

                // Notify both participants
                var participants = new[] { call.CallerId, call.RecipientId };
                foreach (var participantId in participants)
                {
                    await SendToUser(participantId, "CallEnded", new
                    {
                        callId,
                        endedBy = userId.Value,
                        timestamp = DateTime.UtcNow
                    });
                }

                logger.LogInformation("Call {CallId} ended by {UserId}", callId, userId.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error ending call");
                await Clients.Caller.SendAsync("CallError", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Send WebRTC signal (offer, answer, ICE candidate)
        /// </summary>
        public async Task SendCallSignal(string callId, string signalType, object signalData)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var call = await callManager.GetCall(callId);
                if (call == null)
                    return;

                // Determine target participant
                var targetId = call.CallerId == userId.Value ? call.RecipientId : call.CallerId;

                await SendToUser(targetId, "CallSignal", new
                {
                    callId,
                    signalType,
                    signalData,
                    fromUserId = userId.Value,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error sending call signal");
                await Clients.Caller.SendAsync("CallError", new { message = ex.Message });
            }
        }

        #endregion
        #region Chat Management Methods

        /// <summary>
        /// Get chat history
        /// </summary>
        public async Task GetChatHistory(int chatId, int page = 1, int pageSize = 50, DateTime? before = null)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var messages = await messageService.GetChatMessagesAsync(chatId, page, pageSize, before);
                await Clients.Caller.SendAsync("ChatHistory", new { chatId, messages, page, hasMore = messages.Count == pageSize });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting chat history for chat {ChatId}", chatId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Get user's chats
        /// </summary>
        public async Task GetUserChats(int page = 1, int pageSize = 20)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var chats = await chatService.GetUserChatsAsync(userId.Value, page, pageSize);
                await Clients.Caller.SendAsync("UserChats", chats);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error getting user chats");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Delete a chat
        /// </summary>
        public async Task DeleteChat(int chatId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var success = await chatService.DeleteChatAsync(chatId, userId.Value);

                if (success)
                {
                    await Clients.Caller.SendAsync("ChatDeleted", new { chatId });
                    await UpdateUserChatList(userId.Value);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error deleting chat {ChatId}", chatId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Mute a chat
        /// </summary>
        public async Task MuteChat(int chatId, bool isGroup = false, int durationDays = 7)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var muteUntil = DateTime.UtcNow.AddDays(durationDays);

                if (isGroup)
                {
                    await chatService.MuteGroupForUserAsync(chatId, userId.Value, muteUntil);
                }
                else
                {
                    await chatService.MuteChatAsync(chatId, userId.Value, muteUntil);
                }

                await Clients.Caller.SendAsync("ChatMuted", new { chatId, isGroup, muteUntil });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error muting chat {ChatId}", chatId);
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        #endregion

        #region Search Methods

        /// <summary>
        /// Search messages in a chat
        /// </summary>
        public async Task SearchMessages(int chatId, string searchTerm, int page = 1, int pageSize = 50)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    throw new HubException("User not authenticated");

                var messages = await messageService.SearchMessagesInChatAsync(chatId, searchTerm, page, pageSize);
                await Clients.Caller.SendAsync("SearchResults", new { chatId, searchTerm, messages, page });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error searching messages");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        /// <summary>
        /// Search users
        /// </summary>
        public async Task SearchUsers(string searchTerm, int limit = 20)
        {
            try
            {
                var users = await userService.SearchUsersAsync(searchTerm, limit);
                await Clients.Caller.SendAsync("UserSearchResults", new { searchTerm, users });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error searching users");
                await Clients.Caller.SendAsync("Error", new { message = ex.Message });
            }
        }

        #endregion

        #region Helper Methods

        private int? GetUserId()
        {
            var userIdClaim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            return null;
        }

        // Hubs/ChatHub.cs - Add this helper method with debug

        private async Task SendToUser(int userId, string method, object data)
        {
            var connections = await connectionManager.GetUserConnections(userId);

            // Debug logging
            logger.LogInformation("=== SendToUser Debug ===");
            logger.LogInformation("Target UserId: {UserId}", userId);
            logger.LogInformation("Method: {Method}", method);
            logger.LogInformation("Connections found: {Count}", connections.Count);

            if (!connections.Any())
            {
                logger.LogWarning("No connections found for user {UserId}. User may be offline.", userId);
                return;
            }

            foreach (var connectionId in connections)
            {
                logger.LogInformation("Sending to connection: {ConnectionId}", connectionId);
                await Clients.Client(connectionId).SendAsync(method, data);
            }
        }

        private async Task UpdateUserChatList(int userId)
        {
            var chats = await chatService.GetUserChatsAsync(userId, 1, 20);
            await SendToUser(userId, "ChatListUpdated", new { privateChats = chats });
        }

        private async Task UpdateGroupChatList(int groupId)
        {
            var group = await chatService.GetGroupChatAsync(groupId);
            if (group != null)
            {
                var members = await chatService.GetGroupMembersAsync(groupId);
                foreach (var member in members)
                {
                    await UpdateUserChatList(member.UserId);
                }
            }
        }

        #endregion
    }
}
