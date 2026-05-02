import { useEffect, useRef } from "react";
import { useTheme } from "next-themes";
import Sidebar from "./Sidebar";
import ChatArea from "./ChatArea";
import RightPanel from "./RightPanel";
import { useChat } from "../../context/ChatContext";
import { useState } from "react";
import { VoiceCallModal } from "../call/VoiceCall";

interface ChatDashboardProps {
  onLogout: () => void;
  onError?: (message: string) => void;
}

export default function ChatDashboard({ onLogout }: ChatDashboardProps) {
  const {
    chats,
    activeChat,
    messages,
    isLoading,
    isLoadingMessages,
    hasMoreMessages,
    onlineUsers,
    typingUsers,
    setActiveChat,
    sendMessage,
    editMessage,
    deleteMessage,
    addReaction,
    sendTyping,
    fetchChats,
    fetchMessages,
    loadMoreMessages,
    startDirectChat,
    searchUsers,
    incomingCall,
    isInCall,
    callState,
    activeCall,
    acceptCall,
    rejectCall,
    endCall,
    remoteStream,
    localStream,
  } = useChat();

  const [isSidebarOpen, setIsSidebarOpen] = useState(true);
  const [isRightPanelOpen, setIsRightPanelOpen] = useState(false);
  const { theme, setTheme } = useTheme();
  const messagesEndRef = useRef<HTMLDivElement>(null);
  const loadMoreRef = useRef<HTMLDivElement>(null);

  // Initial fetch
  useEffect(() => {
    fetchChats();
  }, [fetchChats]);

  // Set first chat as active if none selected
  useEffect(() => {
    if (chats.length > 0 && !activeChat) {
      handleSelectChat(chats[0]);
    }
  }, [chats, activeChat]);

  const handleSelectChat = async (chat: any) => {
    setActiveChat(chat);
    await fetchMessages(chat.id, chat.type === "group");

    if (window.innerWidth < 768) {
      setIsSidebarOpen(false);
    }
  };

  // Setup intersection observer for infinite scroll
  useEffect(() => {
    const observer = new IntersectionObserver(
      (entries) => {
        if (
          entries[0].isIntersecting &&
          hasMoreMessages &&
          !isLoadingMessages
        ) {
          loadMoreMessages();
        }
      },
      { threshold: 0.1 },
    );

    if (loadMoreRef.current) {
      observer.observe(loadMoreRef.current);
    }

    return () => observer.disconnect();
  }, [loadMoreMessages, hasMoreMessages, isLoadingMessages]);

  const getTypingUsersString = (): string => {
    const typingUserIds = Array.from(typingUsers.keys());
    if (typingUserIds.length === 0) return "";
    if (typingUserIds.length === 1) return "Someone is typing...";
    if (typingUserIds.length === 2) return "2 people are typing...";
    return "Several people are typing...";
  };

  if (isLoading && chats.length === 0) {
    return (
      <div className="flex h-screen items-center justify-center bg-background">
        <div className="text-center">
          <div className="w-12 h-12 border-4 border-primary border-t-transparent rounded-full animate-spin mx-auto mb-4" />
          <p className="text-muted-foreground">Loading chats...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="flex h-screen overflow-hidden bg-background">
      <Sidebar
        chats={chats}
        activeChat={activeChat}
        onSelectChat={handleSelectChat}
        onLogout={onLogout}
        isOpen={isSidebarOpen}
        onToggle={() => setIsSidebarOpen(!isSidebarOpen)}
        theme={theme}
        onThemeToggle={() => setTheme(theme === "dark" ? "light" : "dark")}
        onlineUsers={onlineUsers}
        onSearchUsers={searchUsers}
        onStartDirectChat={startDirectChat}
      />

      <ChatArea
        chat={activeChat}
        messages={messages}
        onSendMessage={sendMessage}
        onEditMessage={editMessage}
        onDeleteMessage={deleteMessage}
        onAddReaction={addReaction}
        // onTyping={sendTyping}
        onToggleSidebar={() => setIsSidebarOpen(!isSidebarOpen)}
        onToggleRightPanel={() => setIsRightPanelOpen(!isRightPanelOpen)}
        isLoading={isLoadingMessages}
        typingUsers={getTypingUsersString()}
        messagesEndRef={messagesEndRef}
        loadMoreRef={loadMoreRef}
        hasMoreMessages={hasMoreMessages}
      />

      {isRightPanelOpen && activeChat && (
        <RightPanel
          chat={activeChat}
          onClose={() => setIsRightPanelOpen(false)}
        />
      )}
      {incomingCall && (
        <VoiceCallModal
          isOpen={true}
          type="incoming"
          callerName={incomingCall.callerName}
          onAccept={() => acceptCall(incomingCall.callId)}
          onReject={() => rejectCall(incomingCall.callId)}
        />
      )}

      {/* Active Call Modal */}
      {activeCall && isInCall && (
        <VoiceCallModal
          isOpen={true}
          type="active"
          calleeName={activeCall.withUserName}
          onEnd={() => endCall()}
          remoteStream={remoteStream}
          localStream={localStream}
          callState={callState}
        />
      )}
    </div>
  );
}
