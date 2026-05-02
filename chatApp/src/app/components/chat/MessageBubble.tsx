import { motion } from 'motion/react';
import { Check, CheckCheck } from 'lucide-react';
import { Message } from './types';
import { format } from 'date-fns';

interface MessageBubbleProps {
  message: Message;
  isGroupChat: boolean;
  showAvatar: boolean;
  onEdit?: (messageId: string, newContent: string) => void;
  onDelete?: (messageId: string, forEveryone: boolean) => void;
  onAddReaction?: (messageId: string, reaction: string) => void;
  isOwnMessage?: boolean;
}

export default function MessageBubble({
  message,
  isGroupChat,
  showAvatar,
  onEdit,
  onDelete,
  onAddReaction,
  isOwnMessage,
}: MessageBubbleProps) {
  const isMe = isOwnMessage ?? message.senderId === 'me';

  return (
    <motion.div
      initial={{ opacity: 0, y: 20, scale: 0.95 }}
      animate={{ opacity: 1, y: 0, scale: 1 }}
      exit={{ opacity: 0, scale: 0.95 }}
      transition={{ duration: 0.3, type: 'spring', damping: 20 }}
      className={`flex gap-3 ${isMe ? 'flex-row-reverse' : 'flex-row'}`}
    >
      {/* Avatar for received messages */}
      {!isMe && (
        <div className="flex-shrink-0">
          {showAvatar ? (
            message.senderAvatar ? (
              <img
                src={message.senderAvatar}
                alt={message.senderName}
                className="w-8 h-8 rounded-full object-cover"
              />
            ) : (
              <div className="w-8 h-8 rounded-full bg-gradient-to-br from-purple-600 to-blue-600 flex items-center justify-center text-white text-xs font-medium">
                {message.senderName[0]}
              </div>
            )
          ) : (
            <div className="w-8 h-8" />
          )}
        </div>
      )}

      {/* Message Content */}
      <div className={`flex flex-col max-w-[70%] ${isMe ? 'items-end' : 'items-start'}`}>
        {/* Sender Name (for group chats, received messages only) */}
        {!isMe && isGroupChat && showAvatar && (
          <span className="text-xs text-muted-foreground mb-1 px-1">
            {message.senderName}
          </span>
        )}

        {/* Message Bubble */}
        <motion.div
          whileHover={{ scale: 1.02 }}
          className={`px-4 py-2.5 rounded-2xl ${
            isMe
              ? 'bg-gradient-to-br from-purple-600 to-blue-600 text-white rounded-br-md'
              : 'bg-secondary text-foreground rounded-bl-md'
          } shadow-sm`}
        >
          <p className="text-sm leading-relaxed break-words">{message.content}</p>
        </motion.div>
        <div className="flex items-center gap-2 mt-1 px-1">
          {onAddReaction && (
            <button
              type="button"
              onClick={() => onAddReaction(message.id, '👍')}
              className="text-xs text-muted-foreground hover:text-foreground"
            >
              +reaction
            </button>
          )}
          {isMe && onEdit && (
            <button
              type="button"
              onClick={() => onEdit(message.id, message.content)}
              className="text-xs text-muted-foreground hover:text-foreground"
            >
              edit
            </button>
          )}
          {isMe && onDelete && (
            <button
              type="button"
              onClick={() => onDelete(message.id, true)}
              className="text-xs text-muted-foreground hover:text-foreground"
            >
              delete
            </button>
          )}
        </div>

        {/* Timestamp and Status */}
        <div className={`flex items-center gap-1 mt-1 px-1 ${isMe ? 'flex-row-reverse' : 'flex-row'}`}>
          <span className="text-xs text-muted-foreground">
            {format(message.timestamp, 'HH:mm')}
          </span>
          {isMe && (
            <div className="text-muted-foreground">
              {message.status === 'sending' && (
                <motion.div
                  animate={{ rotate: 360 }}
                  transition={{ duration: 1, repeat: Infinity, ease: 'linear' }}
                  className="w-3 h-3 border-2 border-current border-t-transparent rounded-full"
                />
              )}
              {message.status === 'delivered' && <Check className="w-3 h-3" />}
              {message.status === 'read' && <CheckCheck className="w-3 h-3 text-blue-400" />}
            </div>
          )}
        </div>
      </div>
    </motion.div>
  );
}
