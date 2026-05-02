import { useState, useRef, useEffect, type RefObject } from "react";
import { motion, AnimatePresence } from "motion/react";
import {
  Menu,
  Phone,
  Video,
  MoreVertical,
  Smile,
  Paperclip,
  Send,
  Info,
} from "lucide-react";
import { Chat, Message } from "./types";
import MessageBubble from "./MessageBubble";
import TypingIndicator from "./TypingIndicator";
import { useChat } from "../../context/ChatContext";

interface ChatAreaProps {
  chat: Chat | null;
  messages: Message[];
  onSendMessage: (content: string, replyToMessageId?: string) => void;
  onEditMessage?: (messageId: string, newContent: string) => void;
  onDeleteMessage?: (messageId: string, forEveryone: boolean) => void;
  onAddReaction?: (messageId: string, reaction: string) => void;
  onTyping?: (isTyping: boolean) => void;
  onToggleSidebar: () => void;
  onToggleRightPanel: () => void;
  isLoading?: boolean;
  typingUsers?: string;
  messagesEndRef?: RefObject<HTMLDivElement | null>;
  loadMoreRef?: RefObject<HTMLDivElement | null>;
  hasMoreMessages?: boolean;
}

export default function ChatArea({
  chat,
  messages,
  onSendMessage,
  onEditMessage,
  onDeleteMessage,
  onAddReaction,
  onTyping,
  onToggleSidebar,
  onToggleRightPanel,
  isLoading,
  typingUsers,
  messagesEndRef,
  loadMoreRef,
  hasMoreMessages,
}: ChatAreaProps) {
  const [messageInput, setMessageInput] = useState("");
  const localMessagesEndRef = useRef<HTMLDivElement>(null);
  const effectiveMessagesEndRef = messagesEndRef ?? localMessagesEndRef;

  const { startCall, isInCall } = useChat();

  const handleCall = () => {
    if (chat?.type === "direct" && chat.participantId) {
      startCall(chat.participantId);
    }
  };

  const scrollToBottom = () => {
    effectiveMessagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  };

  useEffect(() => {
    scrollToBottom();
  }, [messages]);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (messageInput.trim()) {
      onSendMessage(messageInput.trim());
      // onTyping?.(false);
      setMessageInput("");
    }
  };

  useEffect(() => {
    // Only trigger typing indicator if input changes and there is an active chat
    if (chat) {
      onTyping?.(messageInput.trim().length > 0);
    }
  }, [messageInput, onTyping, chat]);

  if (!chat) {
    return (
      <div className="flex-1 flex items-center justify-center bg-background">
        <div className="text-center">
          <div className="w-24 h-24 mx-auto mb-4 bg-gradient-to-br from-purple-600 to-blue-600 rounded-3xl flex items-center justify-center">
            <motion.div
              animate={{ rotate: 360 }}
              transition={{ duration: 20, repeat: Infinity, ease: "linear" }}
            >
              <MessageCircle className="w-12 h-12 text-white" />
            </motion.div>
          </div>
          <h3 className="text-xl font-medium text-foreground mb-2">
            Select a chat to start messaging
          </h3>
          <p className="text-muted-foreground">
            Choose from your existing conversations or start a new one
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex-1 flex flex-col bg-background">
      {/* Chat Header */}
      <div className="h-16 border-b border-border px-4 flex items-center justify-between bg-card/50 backdrop-blur-sm">
        <div className="flex items-center gap-3">
          <button
            onClick={onToggleSidebar}
            className="p-2 hover:bg-accent rounded-lg transition-colors md:hidden"
          >
            <Menu className="w-5 h-5" />
          </button>

          <div className="relative">
            {chat.type === "direct" && chat.avatar ? (
              <>
                <img
                  src={chat.avatar}
                  alt={chat.name}
                  className="w-10 h-10 rounded-full object-cover"
                />
                {chat.online && (
                  <div className="absolute bottom-0 right-0 w-3 h-3 bg-green-500 rounded-full border-2 border-card" />
                )}
              </>
            ) : (
              <div className="w-10 h-10 rounded-full bg-gradient-to-br from-purple-600 to-blue-600 flex items-center justify-center">
                <Users className="w-5 h-5 text-white" />
              </div>
            )}
          </div>

          <div>
            <h3 className="font-medium text-foreground">{chat.name}</h3>
            <p className="text-xs text-muted-foreground">
              {chat.type === "direct"
                ? chat.online
                  ? "Online"
                  : "Offline"
                : `${chat.memberCount} members`}
            </p>
          </div>
        </div>

        <div className="flex items-center gap-1">
          <button 
          onClick={handleCall}
          disabled={isInCall}
          className="p-2 hover:bg-accent rounded-lg transition-colors">
            <Phone className="w-5 h-5 text-foreground" />
          </button>
          <button className="p-2 hover:bg-accent rounded-lg transition-colors">
            <Video className="w-5 h-5 text-foreground" />
          </button>
          <button
            onClick={onToggleRightPanel}
            className="p-2 hover:bg-accent rounded-lg transition-colors"
          >
            <Info className="w-5 h-5 text-foreground" />
          </button>
          <button className="p-2 hover:bg-accent rounded-lg transition-colors">
            <MoreVertical className="w-5 h-5 text-foreground" />
          </button>
        </div>
      </div>

      {/* Messages Container */}
      <div className="flex-1 overflow-y-auto px-4 py-6 space-y-4">
        <AnimatePresence initial={false}>
          {messages.map((message, index) => (
            <MessageBubble
              key={message.id}
              message={message}
              isGroupChat={chat.type === "group"}
              isOwnMessage={message.senderId === "me"}
              onEdit={onEditMessage}
              onDelete={onDeleteMessage}
              onAddReaction={onAddReaction}
              showAvatar={
                index === 0 ||
                messages[index - 1]?.senderId !== message.senderId
              }
            />
          ))}
        </AnimatePresence>

        {isLoading && (
          <p className="text-center text-xs text-muted-foreground">
            Loading messages...
          </p>
        )}
        {typingUsers && <TypingIndicator text={typingUsers} />}
        {hasMoreMessages && <div ref={loadMoreRef} />}
        <div ref={effectiveMessagesEndRef} />
      </div>

      {/* Message Input */}
      <div className="border-t border-border p-4 bg-card/50 backdrop-blur-sm">
        <form onSubmit={handleSubmit} className="flex items-end gap-3">
          <button
            type="button"
            className="p-2 hover:bg-accent rounded-lg transition-colors text-muted-foreground hover:text-foreground"
          >
            <Paperclip className="w-5 h-5" />
          </button>

          <div className="flex-1 relative">
            <textarea
              value={messageInput}
              onChange={(e) => setMessageInput(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === "Enter" && !e.shiftKey) {
                  e.preventDefault();
                  handleSubmit(e);
                }
              }}
              placeholder="Type a message..."
              rows={1}
              className="w-full px-4 py-3 pr-12 bg-secondary rounded-xl border border-border focus:border-purple-500 focus:ring-2 focus:ring-purple-500/20 transition-all outline-none resize-none max-h-32"
            />
            <button
              type="button"
              className="absolute right-3 bottom-3 text-muted-foreground hover:text-foreground transition-colors"
            >
              <Smile className="w-5 h-5" />
            </button>
          </div>

          <motion.button
            type="submit"
            whileHover={{ scale: 1.05 }}
            whileTap={{ scale: 0.95 }}
            disabled={!messageInput.trim()}
            className="p-3 bg-gradient-to-r from-purple-600 to-blue-600 text-white rounded-xl shadow-lg hover:shadow-xl transition-all disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <Send className="w-5 h-5" />
          </motion.button>
        </form>
      </div>
    </div>
  );
}

function MessageCircle({ className }: { className?: string }) {
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      width="24"
      height="24"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
    >
      <path d="M7.9 20A9 9 0 1 0 4 16.1L2 22Z" />
    </svg>
  );
}

function Users({ className }: { className?: string }) {
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      width="24"
      height="24"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
    >
      <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
      <circle cx="9" cy="7" r="4" />
      <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
      <path d="M16 3.13a4 4 0 0 1 0 7.75" />
    </svg>
  );
}
