// services/signalr.ts
import * as signalR from "@microsoft/signalr";
import apiService, { Message, Chat, GroupChat, User } from "./api";
import { SERVER_BASE_URL } from "./config";

export type SignalREventHandler = (data: any) => void;

class SignalRService {
  public connection: signalR.HubConnection | null = null;
  private eventHandlers: Map<string, SignalREventHandler[]> = new Map();
  private isConnecting = false;
  private reconnectAttempts = 0;
  private maxReconnectAttempts = 10;
  private isInitialized = false;

  constructor() {
    console.log("🔧 SignalRService constructor called");
    this.isInitialized = true;
    this.registerDefaultEventHandlers();
  }
  public getIsInitialized() {
    return this.isInitialized;
  }

  public setupHandlers() {
    this.registerDefaultEventHandlers();
  }
  private registerDefaultEventHandlers() {
    this.on(
      "ReceivePrivateMessage",
      (data: { message: Message; chat: Chat }) => {
        console.log("✅ ReceivePrivateMessage received:", data);
        this.emit("newPrivateMessage", data);
      },
    );
    // Group messages
    this.on(
      "ReceiveGroupMessage",
      (data: { message: Message; groupId: number }) => {
        console.log("✅ ReceiveGroupMessage received:", data);
        this.emit("newGroupMessage", data);
      },
    );

    // Message events
    this.on("MessageSent", (message: Message) => {
      console.log("✅ MessageSent received:", message);
      this.emit("messageSent", message);
    });

    this.on("MessageEdited", (message: Message) => {
      console.log("✅ MessageEdited received:", message);
      this.emit("messageEdited", message);
    });

    this.on(
      "MessageDeleted",
      (data: { messageId: number; forEveryone: boolean }) => {
        console.log("✅ MessageDeleted received:", data);
        this.emit("messageDeleted", data);
      },
    );

    this.on(
      "ReactionUpdated",
      (data: { messageId: number; reactions: any[] }) => {
        console.log("✅ ReactionUpdated received:", data);
        this.emit("reactionUpdated", data);
      },
    );

    this.on(
      "MessagesRead",
      (data: { chatId: number; readByUserId: number; readAt: string }) => {
        console.log("✅ MessagesRead received:", data);
        this.emit("messagesRead", data);
      },
    );

    // User status events
    this.on("UserOnline", (userId: number) => {
      console.log("✅ UserOnline received:", userId);
      this.emit("userOnline", userId);
    });

    this.on("UserOffline", (userId: number) => {
      console.log("✅ UserOffline received:", userId);
      this.emit("userOffline", userId);
    });

    this.on("OnlineUsers", (users: any[]) => {
      console.log("✅ OnlineUsers received:", users);
      this.emit("onlineUsers", users);
    });

    // Typing indicator - CRITICAL: Must be "UserTyping" exactly
    this.on(
      "UserTyping",
      (data: { chatId: number; userId: number; isTyping: boolean }) => {
        console.log("✅ UserTyping received:", data);
        this.emit("userTyping", data);
      },
    );

    // Chat events
    this.on(
      "ChatListUpdated",
      (data: { privateChats: Chat[]; groupChats?: any[] }) => {
        console.log("✅ ChatListUpdated received:", data);
        this.emit("chatListUpdated", data);
      },
    );

    this.on(
      "ChatMuted",
      (data: { chatId: number; isGroup: boolean; muteUntil: string }) => {
        console.log("✅ ChatMuted received:", data);
        this.emit("chatMuted", data);
      },
    );

    this.on("ChatDeleted", (data: { chatId: number }) => {
      console.log("✅ ChatDeleted received:", data);
      this.emit("chatDeleted", data);
    });

    this.on(
      "ChatHistory",
      (data: {
        chatId: number;
        messages: Message[];
        page: number;
        hasMore: boolean;
      }) => {
        console.log("✅ ChatHistory received:", data);
        this.emit("chatHistory", data);
      },
    );

    this.on("UserChats", (chats: Chat[]) => {
      console.log("✅ UserChats received:", chats);
      this.emit("userChats", chats);
    });

    // Group events
    this.on("GroupCreated", (group: any) => {
      console.log("✅ GroupCreated received:", group);
      this.emit("groupCreated", group);
    });

    this.on("GroupJoined", (data: { groupId: number }) => {
      console.log("✅ GroupJoined received:", data);
      this.emit("groupJoined", data);
    });

    this.on("GroupLeft", (data: { groupId: number }) => {
      console.log("✅ GroupLeft received:", data);
      this.emit("groupLeft", data);
    });

    this.on(
      "MembersAdded",
      (data: { groupId: number; memberIds: number[] }) => {
        console.log("✅ MembersAdded received:", data);
        this.emit("membersAdded", data);
      },
    );

    this.on("MemberRemoved", (data: { groupId: number; memberId: number }) => {
      console.log("✅ MemberRemoved received:", data);
      this.emit("memberRemoved", data);
    });

    this.on(
      "MemberRoleUpdated",
      (data: { groupId: number; memberId: number; newRole: number }) => {
        console.log("✅ MemberRoleUpdated received:", data);
        this.emit("memberRoleUpdated", data);
      },
    );

    this.on(
      "InviteCodeGenerated",
      (data: { groupId: number; inviteCode: string }) => {
        console.log("✅ InviteCodeGenerated received:", data);
        this.emit("inviteCodeGenerated", data);
      },
    );

    // Search results
    this.on("SearchResults", (data: any) => {
      console.log("✅ SearchResults received:", data);
      this.emit("searchResults", data);
    });

    this.on("UserSearchResults", (data: any) => {
      console.log("✅ UserSearchResults received:", data);
      this.emit("userSearchResults", data);
    });

    this.on("GroupSearchResults", (data: any) => {
      console.log("✅ GroupSearchResults received:", data);
      this.emit("groupSearchResults", data);
    });

    // Notifications
    this.on("ReceiveNotification", (notification: any) => {
      console.log("✅ ReceiveNotification received:", notification);
      this.emit("notification", notification);
    });

    this.on("ReceiveSystemNotification", (notification: any) => {
      console.log("✅ ReceiveSystemNotification received:", notification);
      this.emit("systemNotification", notification);
    });

    // In registerDefaultEventHandlers() method, add:

    this.on("IncomingAudioCall", (data) => {
      console.log("📞 Incoming audio call:", data);
      this.emit("incomingAudioCall", data);
    });

    this.on("CallAccepted", (data) => {
      console.log("✅ Call accepted:", data);
      this.emit("callAccepted", data);
    });

    this.on("CallRejected", (data) => {
      console.log("❌ Call rejected:", data);
      this.emit("callRejected", data);
    });

    this.on("CallEnded", (data) => {
      console.log("🔚 Call ended:", data);
      this.emit("callEnded", data);
    });

    this.on("CallSignal", (data) => {
      console.log("📡 Call signal:", data);
      this.emit("callSignal", data);
    });

    this.on("StartCall", (data) => {
      console.log("🎬 Start call:", data);
      this.emit("startCall", data);
    });

    this.on("CallError", (data) => {
      console.error("⚠️ Call error:", data);
      this.emit("callError", data);
    });

    this.on("UserInCall", (data) => {
      console.log("📞 User in call:", data);
      this.emit("userInCall", data);
    });

    // Error handling
    this.on("Error", (error: { message: string }) => {
      console.error("❌ SignalR Error:", error);
      this.emit("error", error);
    });
  }

  public async start(): Promise<boolean> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      return true;
    }

    if (this.isConnecting) {
      return new Promise((resolve) => {
        const checkInterval = setInterval(() => {
          if (this.connection?.state === signalR.HubConnectionState.Connected) {
            clearInterval(checkInterval);
            resolve(true);
          } else if (
            this.connection?.state === signalR.HubConnectionState.Disconnected
          ) {
            clearInterval(checkInterval);
            resolve(false);
          }
        }, 100);
      });
    }

    this.isConnecting = true;

    const token = apiService.getAccessToken();
    if (!token) {
      console.error("No access token available");
      this.isConnecting = false;
      return false;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(`${SERVER_BASE_URL}chatHub`, {
        accessTokenFactory: () => apiService.getAccessToken() || "",
        headers: {
          Authorization: `Bearer ${token}`,
        },
        skipNegotiation: false,
        transport:
          signalR.HttpTransportType.WebSockets |
          signalR.HttpTransportType.LongPolling,
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          if (retryContext.elapsedMilliseconds > 60000) {
            return null; // Stop reconnecting after 60 seconds
          }

          this.reconnectAttempts = retryContext.retryReason
            ?.toString()
            .includes("401")
            ? 0
            : this.reconnectAttempts;

          const delay = Math.min(
            1000 * Math.pow(2, this.reconnectAttempts),
            30000,
          );
          this.reconnectAttempts++;
          return delay;
        },
      })
      .configureLogging(signalR.LogLevel.Information)
      .build();

    this.connection.onreconnecting((error) => {
      console.warn("SignalR reconnecting:", error);
      this.emit("reconnecting", error);
    });

    this.connection.onreconnected((connectionId) => {
      console.log("SignalR reconnected:", connectionId);
      this.reconnectAttempts = 0;
      this.emit("reconnected", connectionId);
    });

    this.connection.onclose((error) => {
      console.error("SignalR connection closed:", error);
      this.emit("disconnected", error);
    });

    try {
      await this.connection.start();
      console.log("SignalR connected successfully");
      this.reconnectAttempts = 0;
      this.isConnecting = false;
      this.emit("connected", null);
      return true;
    } catch (error) {
      console.error("SignalR connection failed:", error);
      this.isConnecting = false;
      this.emit("connectionError", error);
      return false;
    }
  }

  public async stop(): Promise<void> {
    if (this.connection) {
      try {
        await this.connection.stop();
        console.log("SignalR stopped");
      } catch (error) {
        console.error("Error stopping SignalR:", error);
      } finally {
        this.connection = null;
        this.reconnectAttempts = 0;
      }
    }
  }

  public on(eventName: string, handler: (...args: any[]) => void) {
    if (!this.connection) return;

    this.connection.on(eventName, handler);

    // Store handler for cleanup
    if (!this.eventHandlers.has(eventName)) {
      this.eventHandlers.set(eventName, []);
    }
    this.eventHandlers.get(eventName)?.push(handler);
  }

  public off(eventName: string, handler?: (...args: any[]) => void) {
    if (!this.connection) return;

    if (handler) {
      this.connection.off(eventName, handler);
      const handlers = this.eventHandlers.get(eventName);
      if (handlers) {
        const index = handlers.indexOf(handler);
        if (index > -1) handlers.splice(index, 1);
      }
    } else {
      this.connection.off(eventName);
      this.eventHandlers.delete(eventName);
    }
  }

  // Event emitter for internal use
  private emit(eventName: string, data: any) {
    const handlers = this.eventHandlers.get(eventName);
    if (handlers) {
      handlers.forEach((handler) => handler(data));
    }
  }

  // Public event subscription
  public subscribe(eventName: string, handler: SignalREventHandler) {
    if (!this.eventHandlers.has(eventName)) {
      this.eventHandlers.set(eventName, []);
    }
    this.eventHandlers.get(eventName)?.push(handler);
  }

  public unsubscribe(eventName: string, handler?: SignalREventHandler) {
    if (handler) {
      const handlers = this.eventHandlers.get(eventName);
      if (handlers) {
        const index = handlers.indexOf(handler);
        if (index > -1) handlers.splice(index, 1);
      }
    } else {
      this.eventHandlers.delete(eventName);
    }
  }

  // Chat Methods
  public async sendPrivateMessage(
    recipientId: number,
    content: string,
    replyToMessageId?: number,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "SendPrivateMessage",
        recipientId,
        content,
        replyToMessageId,
      );
    } else {
      throw new Error("SignalR not connected");
    }
  }

  public async sendGroupMessage(
    groupId: number,
    content: string,
    replyToMessageId?: number,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "SendGroupMessage",
        groupId,
        content,
        replyToMessageId,
      );
    } else {
      throw new Error("SignalR not connected");
    }
  }

  public async editMessage(
    messageId: number,
    newContent: string,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("EditMessage", messageId, newContent);
    }
  }

  public async deleteGroubeMessage(
    messageId: number,
    forEveryone: boolean = true,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("DeleteGroubeMessage", messageId, forEveryone);
    }
  }
  public async deleteMessage(
    messageId: number,
    chatId: number,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("DeleteMessage", messageId, chatId);
    }
  }

  public async addReaction(messageId: number, reaction: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("AddReaction", messageId, reaction);
    }
  }

  public async removeReaction(messageId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("RemoveReaction", messageId);
    }
  }

  public async markAsRead(chatId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("MarkAsRead", chatId);
    }
  }

  public async sendTypingIndicator(
    chatId: number,
    isTyping: boolean,
    isGroup: boolean = false,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("Typing", chatId, isTyping, isGroup);
    }
  }

  // Group Management Methods
  public async createGroup(
    groupName: string,
    memberIds: number[],
    description?: string,
    isPrivate: boolean = false,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "CreateGroup",
        groupName,
        memberIds,
        description,
        isPrivate,
      );
    }
  }

  public async joinGroup(groupId: number, inviteCode?: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("JoinGroup", groupId, inviteCode);
    }
  }

  public async leaveGroup(groupId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("LeaveGroup", groupId);
    }
  }

  public async addGroupMembers(
    groupId: number,
    memberIds: number[],
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("AddGroupMembers", groupId, memberIds);
    }
  }

  public async removeGroupMember(
    groupId: number,
    memberId: number,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("RemoveGroupMember", groupId, memberId);
    }
  }

  public async updateMemberRole(
    groupId: number,
    memberId: number,
    newRole: number,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "UpdateMemberRole",
        groupId,
        memberId,
        newRole,
      );
    }
  }

  public async generateInviteCode(groupId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("GenerateInviteCode", groupId);
    }
  }

  // Chat History Methods
  public async getChatHistory(
    chatId: number,
    page: number = 1,
    pageSize: number = 50,
    before?: string,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "GetChatHistory",
        chatId,
        page,
        pageSize,
        before,
      );
    }
  }

  public async getUserChats(
    page: number = 1,
    pageSize: number = 20,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("GetUserChats", page, pageSize);
    }
  }

  public async deleteChat(chatId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("DeleteChat", chatId);
    }
  }

  public async muteChat(
    chatId: number,
    isGroup: boolean = false,
    durationDays: number = 7,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("MuteChat", chatId, isGroup, durationDays);
    }
  }

  // User Status Methods
  public async getUserStatus(userId: number): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("GetUserStatus", userId);
    }
  }

  public async getOnlineUsers(): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("GetOnlineUsers");
    }
  }

  // Search Methods
  public async searchMessages(
    chatId: number,
    searchTerm: string,
    page: number = 1,
    pageSize: number = 50,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "SearchMessages",
        chatId,
        searchTerm,
        page,
        pageSize,
      );
    }
  }

  public async searchUsers(
    searchTerm: string,
    limit: number = 20,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("SearchUsers", searchTerm, limit);
    }
  }

  public async searchGroups(
    searchTerm: string,
    page: number = 1,
    pageSize: number = 20,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("SearchGroups", searchTerm, page, pageSize);
    }
  }
  // Audio/Video Call Methods
  public async initiateAudioCall(recipientId: number): Promise<string> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      const callId = await this.connection.invoke("InitiateAudioCall", recipientId);
      return callId;
    }
    throw new Error("SignalR not connected");
  }

  public async acceptCall(callId: string, sdpAnswer:string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("AcceptCall", callId, sdpAnswer);
    }
  }

  public async rejectCall(callId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("RejectCall", callId);
    }
  }

  public async endCall(callId: string): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke("EndCall", callId);
    }
  }

  public async sendCallSignal(
    callId: string,
    signalType: string,
    signalData: any,
  ): Promise<void> {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection.invoke(
        "SendCallSignal",
        callId,
        signalType,
        signalData,
      );
    }
  }

  public getConnectionState(): signalR.HubConnectionState | null {
    return this.connection?.state || null;
  }

  public isConnected(): boolean {
    return this.connection?.state === signalR.HubConnectionState.Connected;
  }
}

const signalRService = new SignalRService();
console.log(
  "📡 SignalRService instance created, initialized:",
  signalRService.getIsInitialized(),
);

export default signalRService;
