import { motion } from 'motion/react';
import { Users } from 'lucide-react';
import { Chat } from './types';

interface ChatListItemProps {
  chat: Chat;
  isActive: boolean;
  onClick: () => void;
}

export default function ChatListItem({ chat, isActive, onClick }: ChatListItemProps) {
  return (
    <motion.button
      onClick={onClick}
      whileHover={{ x: 4 }}
      className={`w-full px-4 py-3 flex items-center gap-3 transition-colors relative ${
        isActive
          ? 'bg-sidebar-accent'
          : 'hover:bg-sidebar-accent/50'
      }`}
    >
      {/* Active Indicator */}
      {isActive && (
        <motion.div
          layoutId="activeChat"
          className="absolute left-0 top-0 bottom-0 w-1 bg-gradient-to-b from-purple-600 to-blue-600"
          transition={{ type: 'spring', damping: 25, stiffness: 300 }}
        />
      )}

      {/* Avatar */}
      <div className="relative flex-shrink-0">
        {chat.type === 'direct' && chat.avatar ? (
          <>
            <img
              src={chat.avatar}
              alt={chat.name}
              className="w-12 h-12 rounded-full object-cover"
            />
            {chat.online && (
              <div className="absolute bottom-0 right-0 w-3 h-3 bg-green-500 rounded-full border-2 border-sidebar" />
            )}
          </>
        ) : (
          <div className="w-12 h-12 rounded-full bg-gradient-to-br from-purple-600 to-blue-600 flex items-center justify-center">
            <Users className="w-6 h-6 text-white" />
          </div>
        )}
      </div>

      {/* Chat Info */}
      <div className="flex-1 min-w-0 text-left">
        <div className="flex items-center justify-between mb-1">
          <h4 className="font-medium text-sidebar-foreground truncate">
            {chat.name}
          </h4>
          <span className="text-xs text-muted-foreground flex-shrink-0 ml-2">
            {chat.timestamp}
          </span>
        </div>
        <div className="flex items-center justify-between">
          <p className="text-sm text-muted-foreground truncate">
            {chat.lastMessage}
          </p>
          {chat.unread > 0 && (
            <motion.div
              initial={{ scale: 0 }}
              animate={{ scale: 1 }}
              className="flex-shrink-0 ml-2 min-w-[20px] h-5 px-1.5 bg-gradient-to-r from-purple-600 to-blue-600 text-white text-xs rounded-full flex items-center justify-center"
            >
              {chat.unread > 99 ? '99+' : chat.unread}
            </motion.div>
          )}
        </div>
        {chat.type === 'group' && chat.memberCount && (
          <p className="text-xs text-muted-foreground mt-1">
            {chat.memberCount} members
          </p>
        )}
      </div>
    </motion.button>
  );
}
