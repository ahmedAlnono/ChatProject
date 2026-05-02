import React, {
  createContext,
  useContext,
  useState,
  useEffect,
  useCallback,
  useRef,
} from "react";
import toast from "react-hot-toast";
import apiService, {
  Chat as ApiChat,
  GroupChat as ApiGroupChat,
  Message as ApiMessage,
  User,
} from "../services/api";
import signalRService from "../services/signalr";
import { Chat, Message } from "../components/chat/types";
import webrtcService, { CallState } from "../services/webrtcService";

interface IncomingCall {
  callId: string;
  callerId: number;
  callerName: string;
  timestamp: Date;
}

interface ActiveCall {
  callId: string;
  withUserId: number;
  withUserName: string;
  callType: "audio" | "video";
  startTime: Date;
}
interface ChatContextType {
  chats: Chat[];
  activeChat: Chat | null;
  messages: Message[];
  isLoading: boolean;
  isLoadingMessages: boolean;
  hasMoreMessages: boolean;
  onlineUsers: Set<number>;
  typingUsers: Map<string, number>;
  setActiveChat: (chat: Chat | null) => void;
  sendMessage: (content: string, replyToMessageId?: string) => Promise<void>;
  editMessage: (messageId: string, newContent: string) => Promise<void>;
  deleteMessage: (messageId: string, forEveryone?: boolean) => Promise<void>;
  addReaction: (messageId: string, reaction: string) => Promise<void>;
  sendTyping: (isTyping: boolean) => void;
  fetchChats: () => Promise<void>;
  fetchMessages: (
    chatId: string,
    isGroup?: boolean,
    reset?: boolean,
  ) => Promise<void>;
  loadMoreMessages: () => void;
  startDirectChat: (user: User) => Promise<void>;
  searchUsers: (searchTerm: string) => Promise<User[]>;
  startCall: (recipientId: number) => Promise<void>;
  acceptCall: (callId: string) => Promise<void>;
  rejectCall: (callId: string) => Promise<void>;
  endCall: () => Promise<void>;
  isInCall: boolean;
  incomingCall: IncomingCall | null;
  activeCall: ActiveCall | null;
  remoteStream: MediaStream | null;
  localStream: MediaStream | null;
  callState: "idle" | "calling" | "ringing" | "connected" | "ended";
}

const ChatContext = createContext<ChatContextType | undefined>(undefined);

export const useChat = () => {
  const context = useContext(ChatContext);
  if (!context) {
    throw new Error("useChat must be used within a ChatProvider");
  }
  return context;
};

export const ChatProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const [chats, setChats] = useState<Chat[]>([]);
  const [activeChat, _setActiveChat] = useState<Chat | null>(null);
  const [messages, setMessages] = useState<Message[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [isLoadingMessages, setIsLoadingMessages] = useState(false);
  const [hasMoreMessages, setHasMoreMessages] = useState(true);
  const [currentMessagePage, setCurrentMessagePage] = useState(1);
  const [onlineUsers, setOnlineUsers] = useState<Set<number>>(new Set());
  const [typingUsers, setTypingUsers] = useState<Map<string, number>>(
    new Map(),
  );
  const [incomingCall, setIncomingCall] = useState<IncomingCall | null>(null);
  const [activeCall, setActiveCall] = useState<ActiveCall | null>(null);
  const [isInCall, setIsInCall] = useState(false);
  const [remoteStream, setRemoteStream] = useState<MediaStream | null>(null);
  const [localStream, setLocalStream] = useState<MediaStream | null>(null);
  const [callState, setCallState] = useState<CallState>("idle");
  // Refs to avoid stale closures in SignalR handlers
  const activeChatRef = useRef<Chat | null>(null);
  const chatsRef = useRef<Chat[]>([]);

  const setActiveChat = (chat: Chat | null) => {
    activeChatRef.current = chat;
    _setActiveChat(chat);
  };

  useEffect(() => {
    chatsRef.current = chats;
  }, [chats]);

  // Conversion helpers (moved from ChatDashboard)
  const isCurrentUserMessage = (senderId: number): boolean => {
    const currentUserId = apiService.getCurrentUser()?.id;
    return typeof currentUserId === "number" && senderId === currentUserId;
  };

  const mapMessageStatus = (
    status: number,
  ): "sending" | "sent" | "delivered" | "read" => {
    switch (status) {
      case 0:
        return "sent";
      case 1:
        return "delivered";
      case 2:
        return "read";
      default:
        return "sent";
    }
  };

  const formatTimestamp = (timestamp: string): string => {
    const date = new Date(timestamp);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffMins = Math.floor(diffMs / 60000);
    const diffHours = Math.floor(diffMs / 3600000);
    const diffDays = Math.floor(diffMs / 86400000);

    if (diffMins < 1) return "Just now";
    if (diffMins < 60) return `${diffMins}m ago`;
    if (diffHours < 24) return `${diffHours}h ago`;
    if (diffDays < 7) return `${diffDays}d ago`;
    return date.toLocaleDateString();
  };

  const convertApiMessageToMessage = useCallback(
    (apiMessage: ApiMessage): Message => {
      const isOwnMessage = isCurrentUserMessage(apiMessage.senderId);
      return {
        id: apiMessage.id.toString(),
        senderId: isOwnMessage ? "me" : apiMessage.senderId.toString(),
        senderName: isOwnMessage
          ? "You"
          : apiMessage.sender?.username || "Unknown",
        senderAvatar: apiMessage.sender?.avatarUrl,
        content: apiMessage.content,
        timestamp: new Date(apiMessage.sentAt),
        status: mapMessageStatus(apiMessage.status),
        type: apiMessage.type,
        reactions: apiMessage.reactions,
        replyToMessageId: apiMessage.replyToMessageId?.toString(),
      };
    },
    [],
  );

  const convertApiChatToChat = useCallback((apiChat: ApiChat): Chat => {
    const currentUser = apiService.getCurrentUser();
    const otherParticipant = apiChat.participants.find(
      (p) => p.id !== currentUser?.id,
    );

    return {
      id: apiChat.id.toString(),
      type: "direct",
      name: otherParticipant?.username || "Unknown User",
      avatar: otherParticipant?.avatarUrl ?? null,
      participantId: otherParticipant?.id,
      lastMessage: apiChat.lastMessage?.content || "No messages yet",
      timestamp: formatTimestamp(
        apiChat.lastMessage?.sentAt || apiChat.createdAt,
      ),
      unread: apiChat.unreadCount,
      online: otherParticipant?.isOnline || false,
      lastMessageAt: apiChat.lastMessageAt,
      isMuted: apiChat.isMuted,
    };
  }, []);

  const convertApiGroupToChat = useCallback((apiGroup: ApiGroupChat): Chat => {
    return {
      id: apiGroup.id.toString(),
      type: "group",
      name: apiGroup.name,
      avatar: apiGroup.avatarUrl ?? null,
      lastMessage: apiGroup.lastMessage?.content || "No messages yet",
      timestamp: formatTimestamp(
        apiGroup.lastMessage?.sentAt || apiGroup.createdAt,
      ),
      unread: 0,
      memberCount: apiGroup.memberCount,
      lastMessageAt: apiGroup.lastMessage?.sentAt,
      isMuted: apiGroup.isMuted,
    };
  }, []);

  const fetchChats = useCallback(async () => {
    try {
      setIsLoading(true);
      const [privateChats, groupChats] = await Promise.all([
        apiService.getUserChats(),
        apiService.getUserGroups(),
      ]);

      const convertedChats: Chat[] = [
        ...privateChats.map(convertApiChatToChat),
        ...groupChats.map(convertApiGroupToChat),
      ].sort((a, b) => {
        const timeA = a.lastMessageAt ? new Date(a.lastMessageAt).getTime() : 0;
        const timeB = b.lastMessageAt ? new Date(b.lastMessageAt).getTime() : 0;
        return timeB - timeA;
      });

      setChats(convertedChats);
    } catch (error) {
      console.error("Error fetching chats:", error);
      toast.error("Failed to load chats");
    } finally {
      setIsLoading(false);
    }
  }, [convertApiChatToChat, convertApiGroupToChat]);

  const fetchMessages = useCallback(
    async (
      chatId: string,
      isGroup: boolean = false,
      resetMessages: boolean = true,
    ) => {
      try {
        const parsedChatId = parseInt(chatId);
        if (isNaN(parsedChatId)) return;

        setIsLoadingMessages(true);

        if (resetMessages) {
          setMessages([]);
          setCurrentMessagePage(1);
        }

        const page = resetMessages ? 1 : currentMessagePage;
        const fetchedMessages = await apiService.getChatMessages(
          parsedChatId,
          page,
          50,
        );

        const convertedMessages = fetchedMessages.map((msg) =>
          convertApiMessageToMessage(msg),
        );

        if (resetMessages) {
          setMessages(convertedMessages);
          setCurrentMessagePage(2);
        } else {
          setMessages((prev) => [...convertedMessages, ...prev]);
          setCurrentMessagePage((prev) => prev + 1);
        }

        setHasMoreMessages(fetchedMessages.length === 50);
        await apiService.markMessagesAsRead(parsedChatId);
      } catch (error) {
        console.error("Error fetching messages:", error);
        toast.error("Failed to load messages");
      } finally {
        setIsLoadingMessages(false);
      }
    },
    [currentMessagePage, convertApiMessageToMessage],
  );

  const loadMoreMessages = useCallback(() => {
    if (hasMoreMessages && !isLoadingMessages && activeChatRef.current) {
      fetchMessages(
        activeChatRef.current.id,
        activeChatRef.current.type === "group",
        false,
      );
    }
  }, [hasMoreMessages, isLoadingMessages, fetchMessages]);

  const sendMessage = async (content: string, replyToMessageId?: string) => {
    const currentChat = activeChatRef.current;
    if (!currentChat) return;

    const tempId = `temp_${Date.now()}`;
    const newMessage: Message = {
      id: tempId,
      senderId: "me",
      senderName: "You",
      content,
      timestamp: new Date(),
      status: "sending",
      replyToMessageId,
    };

    setMessages((prev) => [...prev, newMessage]);

    try {
      if (currentChat.type === "group") {
        await signalRService.sendGroupMessage(
          parseInt(currentChat.id),
          content,
          replyToMessageId ? parseInt(replyToMessageId) : undefined,
        );
      } else {
        const recipientId = currentChat.participantId;
        if (!recipientId) throw new Error("Recipient ID not found");
        await signalRService.sendPrivateMessage(
          recipientId,
          content,
          replyToMessageId ? parseInt(replyToMessageId) : undefined,
        );
      }

      setMessages((prev) =>
        prev.map((msg) =>
          msg.id === tempId ? { ...msg, status: "sent" as const } : msg,
        ),
      );
    } catch (error) {
      console.error("Error sending message:", error);
      setMessages((prev) =>
        prev.map((msg) =>
          msg.id === tempId
            ? { ...msg, status: "sent" as const, error: true }
            : msg,
        ),
      );
      toast.error("Failed to send message");
    }
  };

  const editMessage = async (messageId: string, newContent: string) => {
    try {
      await signalRService.editMessage(parseInt(messageId), newContent);
    } catch (error) {
      console.error("Error editing message:", error);
      toast.error("Failed to edit message");
    }
  };

  const deleteMessage = async (
    messageId: string,
    forEveryone: boolean = true,
  ) => {
    try {
      await signalRService.deleteMessage(
        parseInt(messageId),
        parseInt(activeChat?.id ?? "") ?? 0,
      );
    } catch (error) {
      console.error("Error deleting message:", error);
      toast.error("Failed to delete message");
    }
  };

  const addReaction = async (messageId: string, reaction: string) => {
    try {
      await signalRService.addReaction(parseInt(messageId), reaction);
    } catch (error) {
      console.error("Error adding reaction:", error);
      toast.error("Failed to add reaction");
    }
  };

  const sendTyping = (isTyping: boolean) => {
    const currentChat = activeChatRef.current;
    if (currentChat) {
      signalRService
        .sendTypingIndicator(
          parseInt(currentChat.id),
          isTyping,
          currentChat.type === "group",
        )
        .catch(console.error);
    }
  };

  const startDirectChat = async (user: User) => {
    const existingChat = chatsRef.current.find(
      (c) => c.type === "direct" && c.participantId === user.id,
    );
    if (existingChat) {
      setActiveChat(existingChat);
      await fetchMessages(existingChat.id, false);
      return;
    }

    try {
      const apiChat = await apiService.getOrCreatePrivateChat(user.id);
      const chat = convertApiChatToChat(apiChat);
      setChats((prev) => [chat, ...prev]);
      setActiveChat(chat);
      await fetchMessages(chat.id, false);
    } catch (error) {
      console.error("Failed to start direct chat:", error);
      toast.error("Failed to start chat");
    }
  };

  const searchUsers = async (searchTerm: string) => {
    const trimmed = searchTerm.trim();
    if (trimmed.length < 2) return [];
    const users = await apiService.searchUsers(trimmed, 50);
    const currentUserId = apiService.getCurrentUser()?.id;
    return users.filter((u) => u.id !== currentUserId);
  };

  // const initiateAudioCall = async (recipientId: number) => {
  //   try {
  //     await signalRService.initiateAudioCall(recipientId);
  //   } catch (error) {
  //     console.error("Error initiating call:", error);
  //     toast.error("Failed to initiate call");
  //   }
  // };

  // const sendCallSignal = async (
  //   callId: string,
  //   signalType: string,
  //   signalData: any,
  // ) => {
  //   try {
  //     await signalRService.sendCallSignal(callId, signalType, signalData);
  //   } catch (error) {
  //     console.error("Error sending call signal:", error);
  //   }
  // };

  const startCall = async (recipientId: number) => {
    try {
      await webrtcService.startCall(recipientId);
    } catch (error) {
      console.error("Error starting call:", error);
      toast.error("Failed to start call");
    }
  };

  const acceptCall = async (callId: string) => {
    try {
      await webrtcService.acceptCall(callId);
      setIncomingCall(null);
      setIsInCall(true);
    } catch (error) {
      console.error("Error accepting call:", error);
      toast.error("Failed to accept call");
    }
  };

  const rejectCall = async (callId: string) => {
    try {
      await webrtcService.rejectCall(callId);
      setIncomingCall(null);
    } catch (error) {
      console.error("Error rejecting call:", error);
    }
  };

  const endCall = async () => {
    try {
      await webrtcService.endCall();
      setIsInCall(false);
      setRemoteStream(null);
      setLocalStream(null);
    } catch (error) {
      console.error("Error ending call:", error);
    }
  };

  useEffect(() => {
    webrtcService.on("incomingCall", (data) => {
      setIncomingCall({
        callId: data.callId,
        callerId: data.callerId,
        callerName: data.callerName,
        timestamp: new Date(data.timestamp),
      });
      toast.success(`📞 Incoming call from ${data.callerName}`);
    });

    webrtcService.on("remoteStream", (stream) => {
      setRemoteStream(stream);
    });

    webrtcService.on("callStateChange", (state) => {
      setCallState(state);
    });

    webrtcService.on("callAccepted", () => {
      setIsInCall(true);
      setCallState("connected");
      toast.success("Call connected");
    });

    webrtcService.on("callRejected", () => {
      setIncomingCall(null);
      setIsInCall(false);
      setCallState("ended");
      toast.error("Call was rejected");
    });

    webrtcService.on("callEnded", () => {
      setIncomingCall(null);
      setIsInCall(false);
      setRemoteStream(null);
      setLocalStream(null);
      setCallState("idle");
      toast.success("Call ended");
    });

    webrtcService.on("callError", (data) => {
      toast.error(data.message);
      setCallState("idle");
    });

    return () => {
      webrtcService.off("incomingCall");
      webrtcService.off("remoteStream");
      webrtcService.off("callStateChange");
      webrtcService.off("callAccepted");
      webrtcService.off("callRejected");
      webrtcService.off("callEnded");
      webrtcService.off("callError");
    };
  }, []);

  // SignalR setup
  useEffect(() => {
    const setupSignalR = async () => {
      if (!apiService.isAuthenticated()) return;

      await signalRService.start();
      signalRService.setupHandlers();

      signalRService.subscribe("newPrivateMessage", (data) => {
        const { message, chat } = data;
        const currentActiveChat = activeChatRef.current;

        if (currentActiveChat && currentActiveChat.id === chat.id.toString()) {
          const newMessage = convertApiMessageToMessage(message);
          setMessages((prev) => [...prev, newMessage]);
          apiService.markMessagesAsRead(chat.id);
        }

        setChats((prev) =>
          prev.map((c) =>
            c.id === chat.id.toString()
              ? {
                  ...c,
                  lastMessage: message.content,
                  timestamp: formatTimestamp(message.sentAt),
                  unread:
                    currentActiveChat?.id === chat.id.toString()
                      ? 0
                      : c.unread + 1,
                }
              : c,
          ),
        );
      });

      signalRService.subscribe("newGroupMessage", (data) => {
        const { message, groupId } = data;
        const currentActiveChat = activeChatRef.current;

        if (currentActiveChat && currentActiveChat.id === groupId.toString()) {
          const newMessage = convertApiMessageToMessage(message);
          setMessages((prev) => [...prev, newMessage]);
        }

        setChats((prev) =>
          prev.map((c) =>
            c.id === groupId.toString()
              ? {
                  ...c,
                  lastMessage: message.content,
                  timestamp: formatTimestamp(message.sentAt),
                }
              : c,
          ),
        );
      });

      signalRService.subscribe("messageEdited", (editedMessage) => {
        setMessages((prev) =>
          prev.map((msg) =>
            msg.id === editedMessage.id.toString()
              ? {
                  ...msg,
                  content: editedMessage.content,
                  isEdited: true,
                  editedAt: new Date(editedMessage.editedAt),
                }
              : msg,
          ),
        );
      });

      signalRService.subscribe("messageDeleted", (data) => {
        const { messageId, forEveryone } = data;
        if (forEveryone) {
          setMessages((prev) =>
            prev.filter((msg) => msg.id !== messageId.toString()),
          );
        } else {
          setMessages((prev) =>
            prev.map((msg) =>
              msg.id === messageId.toString()
                ? {
                    ...msg,
                    content: "This message was deleted",
                    isDeleted: true,
                  }
                : msg,
            ),
          );
        }
      });

      signalRService.subscribe("reactionUpdated", (data) => {
        const { messageId, reactions } = data;
        setMessages((prev) =>
          prev.map((msg) =>
            msg.id === messageId.toString() ? { ...msg, reactions } : msg,
          ),
        );
      });

      signalRService.subscribe("userTyping", (data) => {
        const { chatId, userId, isTyping } = data;
        const currentActiveChat = activeChatRef.current;
        const currentUserId = apiService.getCurrentUser()?.id;

        if (
          currentActiveChat &&
          currentActiveChat.id === chatId.toString() &&
          userId !== currentUserId
        ) {
          setTypingUsers((prev) => {
            const newMap = new Map(prev);
            if (isTyping) newMap.set(userId.toString(), Date.now());
            else newMap.delete(userId.toString());
            return newMap;
          });
        }
      });

      signalRService.subscribe("onlineUsers", (users) => {
        const userIds = new Set<number>(
          (Array.isArray(users) ? users : [])
            .map((u: any) => (typeof u === "number" ? u : u?.userId))
            .filter((id): id is number => typeof id === "number"),
        );
        setOnlineUsers(userIds);
      });

      signalRService.subscribe("userOnline", (userId) => {
        if (typeof userId === "number")
          setOnlineUsers((prev) => new Set(prev).add(userId));
      });

      signalRService.subscribe("userOffline", (userId) => {
        if (typeof userId === "number") {
          setOnlineUsers((prev) => {
            const next = new Set(prev);
            next.delete(userId);
            return next;
          });
        }
      });

      signalRService.subscribe("chatListUpdated", () => {
        fetchChats();
      });

      signalRService.subscribe("incomingAudioCall", (data) => {
        setIncomingCall({
          callId: data.callId,
          callerId: data.callerId,
          callerName: data.callerName,
          timestamp: new Date(data.timestamp),
        });
        // // Close incoming call modal - CRITICAL: Update state
        // setIncomingCall(null); // Clear incoming call
        // setActiveCall(null); // Clear active call if any
        // setIsInCall(false); // Set in-call status to false
        // setCallState("idle"); // Reset call state

        toast.error(`${data.recipientName || "User"} rejected the call`);
        toast.success(`Incoming call from ${data.callerName}`);
      });

      signalRService.subscribe("CallAccepted", (data) => {
        console.log("✅ Call accepted:", data);

        // Close incoming call modal
        setIncomingCall(null);

        // Open active call modal
        setActiveCall({
          callId: data.callId,
          withUserId: data.recipientId,
          withUserName: data.recipientName,
          callType: "audio",
          startTime: new Date(),
        });

        setIsInCall(true);
        setCallState("connected");
        toast.success("Call connected");
      });

      signalRService.subscribe("CallRejected", (data) => {
        console.log("❌ Call rejected:", data);

        // Close incoming call modal
        setIncomingCall(null);

        // Close active call modal if open
        setActiveCall(null);
        setIsInCall(false);
        setCallState("idle");

        toast.error(`${data.recipientName || "User"} rejected the call`);
      });

      signalRService.subscribe("CallEnded", (data) => {
        console.log("🔚 Call ended:", data);

        // Close all call modals
        setIncomingCall(null);
        setActiveCall(null);
        setIsInCall(false);
        setRemoteStream(null);
        setLocalStream(null);
        setCallState("idle");

        toast.success("Call ended");
      });

      signalRService.subscribe("callSignal", (data) => {
        // Handle WebRTC signaling
        console.log("Call signal received:", data);
        // This will be used by WebRTC peer connection
      });

      signalRService.subscribe("CallError", (data) => {
        console.error("⚠️ Call error:", data);

        // Close all call modals on error
        setIncomingCall(null);
        setActiveCall(null);
        setIsInCall(false);
        setCallState("idle");

        toast.error(data.message || "Call error occurred");
      });

      signalRService.subscribe("startCall", (data) => {
        console.log("🎬 Start call:", data);
        setActiveCall((prev) =>
          prev
            ? {
                ...prev,
                isConnected: true,
                startTime: new Date(data.timestamp),
              }
            : prev,
        );
      });
    };

    setupSignalR();

    return () => {
      signalRService.unsubscribe("newPrivateMessage");
      signalRService.unsubscribe("newGroupMessage");
      signalRService.unsubscribe("messageEdited");
      signalRService.unsubscribe("messageDeleted");
      signalRService.unsubscribe("reactionUpdated");
      signalRService.unsubscribe("userTyping");
      signalRService.unsubscribe("onlineUsers");
      signalRService.unsubscribe("userOnline");
      signalRService.unsubscribe("userOffline");
      signalRService.unsubscribe("chatListUpdated");
    };
  }, [convertApiMessageToMessage, fetchChats]);

  // Sync online status in chats
  useEffect(() => {
    setChats((prev) =>
      prev.map((chat) => {
        if (chat.type === "direct" && chat.participantId) {
          return { ...chat, online: onlineUsers.has(chat.participantId) };
        }
        return chat;
      }),
    );
  }, [onlineUsers]);

  const value = {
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
    activeCall,
    startCall,
    rejectCall,
    acceptCall,
    endCall,
    callState,
    localStream,
    remoteStream,
    isInCall,
  };

  return <ChatContext.Provider value={value}>{children}</ChatContext.Provider>;
};
