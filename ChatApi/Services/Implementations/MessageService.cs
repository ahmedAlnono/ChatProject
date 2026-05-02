// Services/Implementations/MessageService.cs
using ChatApi.Data;
using ChatApi.Models;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApi.Services.Implementations
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MessageService> _logger;
        private readonly ICacheService _cacheService;
        private readonly INotificationService _notificationService;

        public MessageService(
            ApplicationDbContext context,
            ILogger<MessageService> logger,
            ICacheService cacheService,
            INotificationService notificationService)
        {
            _context = context;
            _logger = logger;
            _cacheService = cacheService;
            _notificationService = notificationService;
        }

        public async Task<MessageDto> SendMessageAsync(SendMessageDto sendMessageDto)
        {
            try
            {
                var message = new Message
                {
                    ChatId = sendMessageDto.ChatId,
                    SenderId = sendMessageDto.SenderId,
                    Content = sendMessageDto.Content,
                    Type = sendMessageDto.Type,
                    SentAt = DateTime.UtcNow,
                    Status = MessageStatus.Sent,
                    ReplyToMessageId = sendMessageDto.ReplyToMessageId
                };

                _context.Messages.Add(message);
                
                // Update chat's last message time
                var chat = await _context.Chats.FindAsync(sendMessageDto.ChatId);
                if (chat != null)
                {
                    chat.LastMessageAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                var messageDto = await GetMessageByIdAsync(message.Id);
                
                // Invalidate cache
                await _cacheService.RemoveAsync($"recent_messages_{sendMessageDto.ChatId}");
                
                // Send notifications to other participants
                await _notificationService.NotifyNewMessageAsync(messageDto, new List<int>());

                return messageDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending message");
                throw;
            }
        }

        public async Task<MessageDto?> GetMessageByIdAsync(int messageId)
        {
            try
            {
                var message = await _context.Messages
                    .Include(m => m.Sender)
                    .Include(m => m.ReplyToMessage)
                        .ThenInclude(r => r.Sender)
                    .FirstOrDefaultAsync(m => m.Id == messageId);

                if (message == null)
                    return null;

                return await MapToMessageDto(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting message {MessageId}", messageId);
                return null;
            }
        }

        public async Task<List<MessageDto>> GetChatMessagesAsync(int chatId, int page = 1, int pageSize = 50, DateTime? before = null)
        {
            try
            {
                var query = _context.Messages
                    .Include(m => m.Sender)
                    .Include(m => m.ReplyToMessage)
                        .ThenInclude(r => r.Sender)
                    .Where(m => m.ChatId == chatId && !m.IsDeleted);

                if (before.HasValue)
                {
                    query = query.Where(m => m.SentAt < before.Value);
                }

                var messages = await query
                    .OrderByDescending(m => m.SentAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var messageDtos = new List<MessageDto>();
                foreach (var message in messages.OrderBy(m => m.SentAt))
                {
                    messageDtos.Add(await MapToMessageDto(message));
                }

                return messageDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting messages for chat {ChatId}", chatId);
                return new List<MessageDto>();
            }
        }

        public async Task<MessageDto?> EditMessageAsync(int messageId, int userId, string newContent)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null || message.SenderId != userId)
                    return null;

                message.Content = newContent;
                message.IsEdited = true;
                message.EditedAt = DateTime.UtcNow;
                
                await _context.SaveChangesAsync();
                
                await _cacheService.RemoveAsync($"recent_messages_{message.ChatId}");
                
                return await GetMessageByIdAsync(messageId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing message {MessageId}", messageId);
                return null;
            }
        }

        public async Task<bool> DeleteMessageAsync(int messageId, int userId, bool forEveryone = true)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null || message.SenderId != userId)
                    return false;

                if (forEveryone)
                {
                    message.IsDeleted = true;
                    message.DeletedAt = DateTime.UtcNow;
                    message.Content = "This message was deleted";
                }
                else
                {
                    _context.Messages.Remove(message);
                }
                
                await _context.SaveChangesAsync();
                await _cacheService.RemoveAsync($"recent_messages_{message.ChatId}");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting message {MessageId}", messageId);
                return false;
            }
        }

        public async Task<bool> MarkMessageAsDeliveredAsync(int messageId, int userId)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null || message.SenderId == userId)
                    return false;

                if (message.Status < MessageStatus.Delivered)
                {
                    message.Status = MessageStatus.Delivered;
                    message.DeliveredAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message {MessageId} as delivered", messageId);
                return false;
            }
        }

        public async Task<bool> MarkMessageAsReadAsync(int messageId, int userId)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null || message.SenderId == userId)
                    return false;

                if (message.Status < MessageStatus.Read)
                {
                    message.Status = MessageStatus.Read;
                    message.ReadAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking message {MessageId} as read", messageId);
                return false;
            }
        }

        public async Task<bool> MarkAllChatMessagesAsReadAsync(int chatId, int userId)
        {
            try
            {
                var messages = await _context.Messages
                    .Where(m => m.ChatId == chatId && m.SenderId != userId && m.Status != MessageStatus.Read)
                    .ToListAsync();

                foreach (var message in messages)
                {
                    message.Status = MessageStatus.Read;
                    message.ReadAt = DateTime.UtcNow;
                }
                
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all messages as read in chat {ChatId}", chatId);
                return false;
            }
        }

        public async Task<MessageReadStatusDto?> GetMessageReadStatusAsync(int messageId)
        {
            try
            {
                var message = await _context.Messages
                    .Include(m => m.Chat)
                        .ThenInclude(c => c.Participants)
                            .ThenInclude(p => p.User)
                    .FirstOrDefaultAsync(m => m.Id == messageId);

                if (message == null)
                    return null;

                var participants = message.Chat?.Participants
                    .Select(p => p.User)
                    .Where(u => u != null)
                    .Select(u => u!)
                    .ToList() ?? new List<User>();
                var readBy = new List<UserDto>();
                var deliveredTo = new List<UserDto>();

                // This is simplified - in reality you'd track read/delivered receipts per user
                foreach (var participant in participants.Where(p => p.Id != message.SenderId))
                {
                    deliveredTo.Add(new UserDto
                    {
                        Id = participant.Id,
                        Username = participant.Username,
                        Email = participant.Email,
                        AvatarUrl = participant.AvatarUrl
                    });
                    
                    if (message.Status == MessageStatus.Read)
                    {
                        readBy.Add(new UserDto
                        {
                            Id = participant.Id,
                            Username = participant.Username,
                            Email = participant.Email,
                            AvatarUrl = participant.AvatarUrl
                        });
                    }
                }

                return new MessageReadStatusDto
                {
                    MessageId = messageId,
                    TotalDelivered = deliveredTo.Count,
                    TotalRead = readBy.Count,
                    ReadBy = readBy,
                    DeliveredTo = deliveredTo
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting read status for message {MessageId}", messageId);
                return null;
            }
        }

        public async Task<bool> AddMessageReactionAsync(int messageId, int userId, string reaction)
        {
            try
            {
                var messageReaction = new MessageReaction
                {
                    MessageId = messageId,
                    UserId = userId,
                    Reaction = reaction,
                    ReactedAt = DateTime.UtcNow
                };

                _context.MessageReactions.Add(messageReaction);
                await _context.SaveChangesAsync();
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding reaction to message {MessageId}", messageId);
                return false;
            }
        }

        public async Task<bool> RemoveMessageReactionAsync(int messageId, int userId)
        {
            try
            {
                var reaction = await _context.MessageReactions
                    .FirstOrDefaultAsync(r => r.MessageId == messageId && r.UserId == userId);

                if (reaction != null)
                {
                    _context.MessageReactions.Remove(reaction);
                    await _context.SaveChangesAsync();
                }
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing reaction from message {MessageId}", messageId);
                return false;
            }
        }

        public async Task<List<MessageReactionDto>> GetMessageReactionsAsync(int messageId)
        {
            try
            {
                var reactions = await _context.MessageReactions
                    .Include(r => r.User)
                    .Where(r => r.MessageId == messageId)
                    .ToListAsync();

                return reactions.Select(r => new MessageReactionDto
                {
                    UserId = r.User.Id,
                    Username = r.User.Username,
                    Reaction = r.Reaction,
                    ReactedAt = r.ReactedAt
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting reactions for message {MessageId}", messageId);
                return new List<MessageReactionDto>();
            }
        }

        public async Task<List<MessageDto>> SearchMessagesInChatAsync(int chatId, string searchTerm, int page = 1, int pageSize = 50)
        {
            try
            {
                var messages = await _context.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.ChatId == chatId && m.Content.Contains(searchTerm) && !m.IsDeleted)
                    .OrderByDescending(m => m.SentAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var messageDtos = new List<MessageDto>();
                foreach (var message in messages)
                {
                    messageDtos.Add(await MapToMessageDto(message));
                }

                return messageDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching messages in chat {ChatId}", chatId);
                return new List<MessageDto>();
            }
        }

        public async Task<List<MessageDto>> GetMentionedMessagesAsync(int userId, int page = 1, int pageSize = 50)
        {
            try
            {
                var messages = await _context.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.Content.Contains($"@{userId}") && !m.IsDeleted)
                    .OrderByDescending(m => m.SentAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var messageDtos = new List<MessageDto>();
                foreach (var message in messages)
                {
                    messageDtos.Add(await MapToMessageDto(message));
                }

                return messageDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting mentioned messages for user {UserId}", userId);
                return new List<MessageDto>();
            }
        }

        public async Task<bool> ForwardMessageAsync(ForwardMessageDto forwardMessageDto)
        {
            try
            {
                var originalMessage = await _context.Messages
                    .FirstOrDefaultAsync(m => m.Id == forwardMessageDto.OriginalMessageId);

                if (originalMessage == null)
                    return false;

                foreach (var chatId in forwardMessageDto.TargetChatIds)
                {
                    var forwardedMessage = new Message
                    {
                        ChatId = chatId,
                        SenderId = forwardMessageDto.ForwardedByUserId,
                        Content = originalMessage.Content,
                        Type = originalMessage.Type,
                        SentAt = DateTime.UtcNow,
                        Status = MessageStatus.Sent
                    };
                    
                    _context.Messages.Add(forwardedMessage);
                }
                
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error forwarding message");
                return false;
            }
        }

        public async Task<MessageDto?> ReplyToMessageAsync(ReplyMessageDto replyMessageDto)
        {
            return await SendMessageAsync(new SendMessageDto
            {
                ChatId = replyMessageDto.ChatId,
                SenderId = replyMessageDto.SenderId,
                Content = replyMessageDto.Content,
                ReplyToMessageId = replyMessageDto.OriginalMessageId
            });
        }

        public async Task<bool> PinMessageAsync(int messageId, int userId)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null)
                    return false;

                message.IsPinned = true;
                await _context.SaveChangesAsync();
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pinning message {MessageId}", messageId);
                return false;
            }
        }

        public async Task<bool> UnpinMessageAsync(int messageId, int userId)
        {
            try
            {
                var message = await _context.Messages.FindAsync(messageId);
                
                if (message == null)
                    return false;

                message.IsPinned = false;
                await _context.SaveChangesAsync();
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unpinning message {MessageId}", messageId);
                return false;
            }
        }

        public async Task<List<MessageDto>> GetPinnedMessagesAsync(int chatId)
        {
            try
            {
                var messages = await _context.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.ChatId == chatId && m.IsPinned && !m.IsDeleted)
                    .OrderByDescending(m => m.PinnedAt ?? m.SentAt)
                    .ToListAsync();

                var messageDtos = new List<MessageDto>();
                foreach (var message in messages)
                {
                    messageDtos.Add(await MapToMessageDto(message));
                }

                return messageDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pinned messages for chat {ChatId}", chatId);
                return new List<MessageDto>();
            }
        }

        public async Task<MessageDto> SendMediaMessageAsync(SendMediaMessageDto sendMediaMessageDto, Stream fileStream)
        {
            try
            {
                var message = new Message
                {
                    ChatId = sendMediaMessageDto.ChatId,
                    SenderId = sendMediaMessageDto.SenderId,
                    Content = sendMediaMessageDto.Caption ?? string.Empty,
                    Type = sendMediaMessageDto.MediaType,
                    SentAt = DateTime.UtcNow,
                    Status = MessageStatus.Sent,
                    MediaUrl = sendMediaMessageDto.FileUrl,
                    MediaFileName = sendMediaMessageDto.FileName,
                    MediaSize = sendMediaMessageDto.FileSize
                };

                _context.Messages.Add(message);
                
                var chat = await _context.Chats.FindAsync(sendMediaMessageDto.ChatId);
                if (chat != null)
                {
                    chat.LastMessageAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return await GetMessageByIdAsync(message.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending media message");
                throw;
            }
        }

        public async Task<MessageStatisticsDto> GetMessageStatisticsAsync(int userId)
        {
            try
            {
                var messages = await _context.Messages
                    .Where(m => m.SenderId == userId && !m.IsDeleted)
                    .ToListAsync();

                var messagesPerDay = messages
                    .GroupBy(m => m.SentAt.Date)
                    .ToDictionary(g => g.Key, g => g.Count());

                var topChats = messages
                    .GroupBy(m => m.ChatId)
                    .OrderByDescending(g => g.Count())
                    .Take(5)
                    .ToDictionary(g => g.Key, g => g.Count());

                var reactionUsage = await _context.MessageReactions
                    .Where(r => r.Message.SenderId == userId)
                    .GroupBy(r => r.Reaction)
                    .ToDictionaryAsync(g => g.Key, g => g.Count());

                return new MessageStatisticsDto
                {
                    TotalMessagesSent = messages.Count,
                    TotalMediaMessages = messages.Count(m => m.Type != MessageType.Text),
                    MessagesPerDay = messagesPerDay,
                    TopChats = topChats,
                    AverageMessageLength = messages.Any() ? messages.Average(m => m.Content.Length) : 0,
                    ReactionUsage = reactionUsage
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting message statistics for user {UserId}", userId);
                return new MessageStatisticsDto();
            }
        }

        private async Task<MessageDto> MapToMessageDto(Message message)
        {
            var reactions = await GetMessageReactionsAsync(message.Id);
            
            return new MessageDto
            {
                Id = message.Id,
                ChatId = message.ChatId,
                SenderId = message.SenderId,
                Sender = message.Sender != null ? new UserDto
                {
                    Id = message.Sender.Id,
                    Username = message.Sender.Username,
                    Email = message.Sender.Email,
                    AvatarUrl = message.Sender.AvatarUrl
                } : null,
                Content = message.Content,
                Type = message.Type,
                Status = message.Status,
                SentAt = message.SentAt,
                DeliveredAt = message.DeliveredAt,
                ReadAt = message.ReadAt,
                IsEdited = message.IsEdited,
                EditedAt = message.EditedAt,
                Reactions = reactions,
                ReplyToMessageId = message.ReplyToMessageId,
                ReplyToMessage = message.ReplyToMessage != null ? await MapToMessageDto(message.ReplyToMessage) : null
            };
        }
    }
}
