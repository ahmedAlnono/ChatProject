// Controllers/MessagesController.cs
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
    public class MessagesController : ControllerBase
    {
        private readonly IMessageService _messageService;
        private readonly IChatService _chatService;
        private readonly IConnectionManager _connectionManager;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ILogger<MessagesController> _logger;

        public MessagesController(
            IMessageService messageService,
            IChatService chatService,
            IConnectionManager connectionManager,
            IHubContext<ChatHub> hubContext,
            ILogger<MessagesController> logger)
        {
            _messageService = messageService;
            _chatService = chatService;
            _connectionManager = connectionManager;
            _hubContext = hubContext;
            _logger = logger;
        }

        /// <summary>
        /// Send a new message
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                request.SenderId = userId.Value;
                var message = await _messageService.SendMessageAsync(request);

                await NotifyMessageSentAsync(message);
                
                return Ok(new { success = true, data = message, message = "Message sent successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                return StatusCode(500, new { success = false, message = "An error occurred while sending message" });
            }
        }

        /// <summary>
        /// Get a specific message by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetMessageById(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var message = await _messageService.GetMessageByIdAsync(id);
                if (message == null)
                    return NotFound(new { success = false, message = "Message not found" });

                return Ok(new { success = true, data = message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching message" });
            }
        }

        /// <summary>
        /// Edit a message
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> EditMessage(int id, [FromBody] EditMessageDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var message = await _messageService.EditMessageAsync(id, userId.Value, request.Content);
                if (message == null)
                    return NotFound(new { success = false, message = "Message not found or you don't have permission" });

                await NotifyMessageEditedAsync(message);

                return Ok(new { success = true, data = message, message = "Message edited successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while editing message" });
            }
        }

        /// <summary>
        /// Delete a message
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMessage(int id, [FromQuery] bool forEveryone = true)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var existingMessage = await _messageService.GetMessageByIdAsync(id);
                var result = await _messageService.DeleteMessageAsync(id, userId.Value, forEveryone);
                if (!result)
                    return NotFound(new { success = false, message = "Message not found or you don't have permission" });

                if (existingMessage != null)
                {
                    await NotifyMessageDeletedAsync(existingMessage.ChatId, id, forEveryone);
                }

                return Ok(new { success = true, message = "Message deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while deleting message" });
            }
        }

        /// <summary>
        /// Add reaction to a message
        /// </summary>
        [HttpPost("{id}/reactions")]
        public async Task<IActionResult> AddReaction(int id, [FromBody] AddReactionDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _messageService.AddMessageReactionAsync(id, userId.Value, request.Reaction);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to add reaction" });

                var message = await _messageService.GetMessageByIdAsync(id);
                var reactions = await _messageService.GetMessageReactionsAsync(id);
                if (message != null)
                {
                    await NotifyReactionUpdatedAsync(message.ChatId, id, reactions);
                }

                return Ok(new { success = true, message = "Reaction added successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding reaction to message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while adding reaction" });
            }
        }

        /// <summary>
        /// Remove reaction from a message
        /// </summary>
        [HttpDelete("{id}/reactions")]
        public async Task<IActionResult> RemoveReaction(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _messageService.RemoveMessageReactionAsync(id, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to remove reaction" });

                var message = await _messageService.GetMessageByIdAsync(id);
                var reactions = await _messageService.GetMessageReactionsAsync(id);
                if (message != null)
                {
                    await NotifyReactionUpdatedAsync(message.ChatId, id, reactions);
                }

                return Ok(new { success = true, message = "Reaction removed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing reaction from message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while removing reaction" });
            }
        }

        /// <summary>
        /// Get reactions for a message
        /// </summary>
        [HttpGet("{id}/reactions")]
        public async Task<IActionResult> GetMessageReactions(int id)
        {
            try
            {
                var reactions = await _messageService.GetMessageReactionsAsync(id);
                return Ok(new { success = true, data = reactions });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reactions for message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching reactions" });
            }
        }

        /// <summary>
        /// Forward a message
        /// </summary>
        [HttpPost("{id}/forward")]
        public async Task<IActionResult> ForwardMessage(int id, [FromBody] ForwardMessageDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                request.OriginalMessageId = id;
                request.ForwardedByUserId = userId.Value;
                
                var result = await _messageService.ForwardMessageAsync(request);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to forward message" });

                return Ok(new { success = true, message = "Message forwarded successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error forwarding message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while forwarding message" });
            }
        }

        /// <summary>
        /// Pin a message
        /// </summary>
        [HttpPost("{id}/pin")]
        public async Task<IActionResult> PinMessage(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _messageService.PinMessageAsync(id, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to pin message" });

                return Ok(new { success = true, message = "Message pinned successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pinning message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while pinning message" });
            }
        }

        /// <summary>
        /// Unpin a message
        /// </summary>
        [HttpPost("{id}/unpin")]
        public async Task<IActionResult> UnpinMessage(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _messageService.UnpinMessageAsync(id, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to unpin message" });

                return Ok(new { success = true, message = "Message unpinned successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unpinning message {MessageId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while unpinning message" });
            }
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            return null;
        }

        private async Task NotifyMessageSentAsync(MessageDto message)
        {
            var participants = await _chatService.GetChatParticipantsAsync(message.ChatId);
            var participantIds = participants.Participants.Select(p => p.Id).Distinct().ToList();

            foreach (var participantId in participantIds)
            {
                await SendToUser(participantId, "ReceivePrivateMessage", new { message, chatId = message.ChatId });
                await SendUpdatedChatList(participantId);
            }
        }

        private async Task NotifyMessageEditedAsync(MessageDto message)
        {
            var participants = await _chatService.GetChatParticipantsAsync(message.ChatId);
            var participantIds = participants.Participants.Select(p => p.Id).Distinct().ToList();

            foreach (var participantId in participantIds)
            {
                await SendToUser(participantId, "MessageEdited", message);
                await SendUpdatedChatList(participantId);
            }
        }

        private async Task NotifyMessageDeletedAsync(int chatId, int messageId, bool forEveryone)
        {
            var participants = await _chatService.GetChatParticipantsAsync(chatId);
            var participantIds = participants.Participants.Select(p => p.Id).Distinct().ToList();

            foreach (var participantId in participantIds)
            {
                await SendToUser(participantId, "MessageDeleted", new { messageId, forEveryone });
                await SendUpdatedChatList(participantId);
            }
        }

        private async Task NotifyReactionUpdatedAsync(int chatId, int messageId, object reactions)
        {
            var participants = await _chatService.GetChatParticipantsAsync(chatId);
            var participantIds = participants.Participants.Select(p => p.Id).Distinct().ToList();

            foreach (var participantId in participantIds)
            {
                await SendToUser(participantId, "ReactionUpdated", new { messageId, reactions });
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

    public class EditMessageDto
    {
        public string Content { get; set; } = string.Empty;
    }

    public class AddReactionDto
    {
        public string Reaction { get; set; } = string.Empty;
    }
}
