// Controllers/ChatsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ChatApi.Services.Interfaces;
using ChatApi.Models.DTOs;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using ChatApi.Hubs;

namespace ChatApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ChatsController : ControllerBase
    {
        private readonly IChatService _chatService;
        private readonly IMessageService _messageService;
        private readonly IConnectionManager _connectionManager;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ILogger<ChatsController> _logger;

        public ChatsController(
            IChatService chatService,
            IMessageService messageService,
            IConnectionManager connectionManager,
            IHubContext<ChatHub> hubContext,
            ILogger<ChatsController> logger)
        {
            _chatService = chatService;
            _messageService = messageService;
            _connectionManager = connectionManager;
            _hubContext = hubContext;
            _logger = logger;
        }

        /// <summary>
        /// Get all chats for the current user
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetUserChats([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var chats = await _chatService.GetUserChatsAsync(userId.Value, page, pageSize);
                return Ok(new { success = true, data = chats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user chats");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching chats" });
            }
        }

        /// <summary>
        /// Get a specific chat by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetChatById(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var chat = await _chatService.GetChatByIdAsync(id, userId.Value);
                if (chat == null)
                    return NotFound(new { success = false, message = "Chat not found" });

                return Ok(new { success = true, data = chat });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chat {ChatId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching chat" });
            }
        }

        /// <summary>
        /// Get or create a private chat with another user
        /// </summary>
        [HttpPost("private")]
        public async Task<IActionResult> GetOrCreatePrivateChat([FromBody] CreatePrivateChatDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var chat = await _chatService.GetOrCreatePrivateChatAsync(userId.Value, request.OtherUserId);
                await SendToUser(userId.Value, "PrivateChatCreated", chat);
                await SendToUser(request.OtherUserId, "PrivateChatCreated", chat);
                await SendUpdatedChatList(userId.Value);
                await SendUpdatedChatList(request.OtherUserId);
                return Ok(new { success = true, data = chat });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating private chat with user {OtherUserId}", request.OtherUserId);
                return StatusCode(500, new { success = false, message = "An error occurred while creating chat" });
            }
        }

        /// <summary>
        /// Get messages for a specific chat
        /// </summary>
        [HttpGet("{id}/messages")]
        public async Task<IActionResult> GetChatMessages(
            int id, 
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 50,
            [FromQuery] DateTime? before = null)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                // Verify user has access to this chat
                var chat = await _chatService.GetChatByIdAsync(id, userId.Value);
                if (chat == null)
                    return NotFound(new { success = false, message = "Chat not found" });

                var messages = await _messageService.GetChatMessagesAsync(id, page, pageSize, before);
                return Ok(new { success = true, data = messages });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting messages for chat {ChatId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching messages" });
            }
        }

        /// <summary>
        /// Mark all messages in a chat as read
        /// </summary>
        [HttpPost("{id}/read")]
        public async Task<IActionResult> MarkChatAsRead(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _messageService.MarkAllChatMessagesAsReadAsync(id, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to mark messages as read" });

                await NotifyMessagesReadAsync(id, userId.Value);
                await SendUpdatedChatList(userId.Value);

                return Ok(new { success = true, message = "Messages marked as read" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking chat {ChatId} as read", id);
                return StatusCode(500, new { success = false, message = "An error occurred" });
            }
        }

        /// <summary>
        /// Delete a chat
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteChat(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _chatService.DeleteChatAsync(id, userId.Value);
                if (!result)
                    return NotFound(new { success = false, message = "Chat not found" });

                await SendToUser(userId.Value, "ChatDeleted", new { chatId = id });
                await SendUpdatedChatList(userId.Value);

                return Ok(new { success = true, message = "Chat deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting chat {ChatId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while deleting chat" });
            }
        }

        /// <summary>
        /// Mute a chat
        /// </summary>
        [HttpPost("{id}/mute")]
        public async Task<IActionResult> MuteChat(int id, [FromBody] MuteChatDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var muteUntil = request.MuteUntil ?? DateTime.UtcNow.AddDays(7);
                var result = await _chatService.MuteChatAsync(id, userId.Value, muteUntil);
                
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to mute chat" });

                return Ok(new { success = true, message = "Chat muted successfully", muteUntil });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error muting chat {ChatId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred" });
            }
        }

        /// <summary>
        /// Unmute a chat
        /// </summary>
        [HttpPost("{id}/unmute")]
        public async Task<IActionResult> UnmuteChat(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                // Unmute by setting mute until to past date
                var result = await _chatService.MuteChatAsync(id, userId.Value, DateTime.UtcNow.AddDays(-1));
                
                return Ok(new { success = true, message = "Chat unmuted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unmuting chat {ChatId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred" });
            }
        }

        /// <summary>
        /// Search chats
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchChats([FromQuery] string term, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var results = await _chatService.SearchChatsAsync(userId.Value, term, page, pageSize);
                return Ok(new { success = true, data = results });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching chats");
                return StatusCode(500, new { success = false, message = "An error occurred" });
            }
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            return null;
        }

        private async Task NotifyMessagesReadAsync(int chatId, int readerUserId)
        {
            var participants = await _chatService.GetChatParticipantsAsync(chatId);
            var participantIds = participants.Participants
                .Select(p => p.Id)
                .Where(id => id != readerUserId)
                .Distinct()
                .ToList();

            foreach (var participantId in participantIds)
            {
                await SendToUser(participantId, "MessagesRead", new { chatId, userId = readerUserId });
            }
        }

        private async Task SendUpdatedChatList(int userId)
        {
            var chats = await _chatService.GetUserChatsAsync(userId, 1, 20);
            await SendToUser(userId, "ChatListUpdated", new { privateChats = chats });
        }

        private async Task SendToUser(int userId, string method, object data)
        {
            var connections = await _connectionManager.GetUserConnections(userId);
            foreach (var connectionId in connections)
            {
                await _hubContext.Clients.Client(connectionId).SendAsync(method, data);
            }
        }
    }

    public class CreatePrivateChatDto
    {
        public int OtherUserId { get; set; }
    }

    public class MuteChatDto
    {
        public DateTime? MuteUntil { get; set; }
    }
}
