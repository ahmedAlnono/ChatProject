// services/api.ts
import axios, { AxiosInstance, InternalAxiosRequestConfig, AxiosError } from 'axios';
import { API_BASE_URL } from './config';

export interface ApiResponse<T = any> {
  success: boolean;
  message?: string;
  data?: T;
  errors?: string[];
}

export interface AuthResponse {
  success: boolean;
  message: string;
  accessToken: string;
  refreshToken: string;
  user: User;
  expiresAt: string;
}

export interface User {
  id: number;
  username: string;
  email: string;
  avatarUrl?: string;
  isOnline: boolean;
  lastSeen?: string;
  createdAt: string;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface CreatePrivateChatRequest {
  otherUserId: number;
}

export interface Message {
  id: number;
  chatId: number;
  senderId: number;
  sender?: User;
  content: string;
  type: MessageType;
  status: MessageStatus;
  sentAt: string;
  deliveredAt?: string;
  readAt?: string;
  isEdited: boolean;
  editedAt?: string;
  reactions: MessageReaction[];
  replyToMessageId?: number;
  replyToMessage?: Message;
  mediaUrl?: string;
  mediaFileName?: string;
  mediaSize?: number;
}

export enum MessageType {
  Text = 0,
  Image = 1,
  Video = 2,
  Audio = 3,
  File = 4,
  System = 5
}

export enum MessageStatus {
  Sent = 0,
  Delivered = 1,
  Read = 2
}

export interface MessageReaction {
  userId: number;
  username: string;
  reaction: string;
  reactedAt: string;
}

export interface Chat {
  id: number;
  participants: User[];
  lastMessage?: Message;
  unreadCount: number;
  createdAt: string;
  lastMessageAt?: string;
  isMuted: boolean;
  isArchived: boolean;
}

export interface GroupChat {
  id: number;
  name: string;
  description?: string;
  avatarUrl?: string;
  createdBy?: User;
  memberCount: number;
  userRole: GroupMemberRole;
  lastMessage?: Message;
  createdAt: string;
  isPrivate: boolean;
  isMuted: boolean;
}

export enum GroupMemberRole {
  Member = 0,
  Moderator = 1,
  Admin = 2
}

// Stored user data interface
export interface StoredUserData {
  user: User;
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  loginTime: string;
}

class ApiService {
  private api: AxiosInstance;
  private accessToken: string | null = null;
  private refreshToken: string | null = null;
  private currentUser: User | null = null;
  private tokenExpiry: Date | null = null;
  private isRefreshing = false;
  private failedQueue: Array<{
    resolve: (value: unknown) => void;
    reject: (reason?: any) => void;
    config: InternalAxiosRequestConfig;
  }> = [];

  constructor() {
    this.api = axios.create({
      baseURL: API_BASE_URL,
      headers: {
        'Content-Type': 'application/json',
      },
      timeout: 30000,
      withCredentials: true,
    });

    // Request interceptor
    this.api.interceptors.request.use(
      async (config) => {
        // Check if token is expired before making request
        if (this.tokenExpiry && new Date() >= this.tokenExpiry) {
          await this.refreshAccessToken();
        }
        
        if (this.accessToken) {
          config.headers.Authorization = `Bearer ${this.accessToken}`;
        }
        return config;
      },
      (error) => Promise.reject(error)
    );

    // Response interceptor for token refresh
    this.api.interceptors.response.use(
      (response) => response,
      async (error: AxiosError) => {
        const originalRequest = error.config as InternalAxiosRequestConfig & { _retry?: boolean };
        
        if (error.response?.status === 401 && !originalRequest._retry) {
          if (this.isRefreshing) {
            return new Promise((resolve, reject) => {
              this.failedQueue.push({ resolve, reject, config: originalRequest });
            });
          }

          originalRequest._retry = true;
          this.isRefreshing = true;

          try {
            const refreshed = await this.refreshAccessToken();
            if (refreshed) {
              this.processQueue(null);
              if (originalRequest.headers) {
                originalRequest.headers.Authorization = `Bearer ${this.accessToken}`;
              }
              return this.api(originalRequest);
            } else {
              this.processQueue(new Error('Failed to refresh token'));
              this.logout();
              return Promise.reject(error);
            }
          } catch (err) {
            this.processQueue(err as Error);
            this.logout();
            return Promise.reject(err);
          } finally {
            this.isRefreshing = false;
          }
        }
        
        return Promise.reject(error);
      }
    );

    // Load saved data from localStorage on initialization
    this.loadFromLocalStorage();
  }

  // Load saved authentication data from localStorage
  private loadFromLocalStorage(): void {
    try {
      const storedData = localStorage.getItem('chat_user_data');
      if (storedData) {
        const userData: StoredUserData = JSON.parse(storedData);
        
        // Check if token is still valid
        const expiryDate = new Date(userData.expiresAt);
        if (expiryDate > new Date()) {
          this.accessToken = userData.accessToken;
          this.refreshToken = userData.refreshToken;
          this.currentUser = userData.user;
          this.tokenExpiry = expiryDate;
          
          console.log('Loaded user data from localStorage:', this.currentUser?.username);
        } else {
          // Token expired, clear storage
          console.log('Stored token expired, clearing data');
          this.clearLocalStorage();
        }
      }
    } catch (error) {
      console.error('Error loading from localStorage:', error);
      this.clearLocalStorage();
    }
  }

  // Save authentication data to localStorage
  private saveToLocalStorage(user: User, accessToken: string, refreshToken: string, expiresAt: string): void {
    try {
      const userData: StoredUserData = {
        user,
        accessToken,
        refreshToken,
        expiresAt,
        loginTime: new Date().toISOString()
      };
      localStorage.setItem('chat_user_data', JSON.stringify(userData));
      console.log('Saved user data to localStorage');
    } catch (error) {
      console.error('Error saving to localStorage:', error);
    }
  }

  // Clear localStorage
  private clearLocalStorage(): void {
    try {
      localStorage.removeItem('chat_user_data');
      localStorage.removeItem('remember_me');
      console.log('Cleared localStorage');
    } catch (error) {
      console.error('Error clearing localStorage:', error);
    }
  }

  private processQueue(error: Error | null) {
    this.failedQueue.forEach(promise => {
      if (error) {
        promise.reject(error);
      } else {
        if (promise.config.headers) {
          promise.config.headers.Authorization = `Bearer ${this.accessToken}`;
        }
        this.api(promise.config).then(promise.resolve).catch(promise.reject);
      }
    });
    this.failedQueue = [];
  }

  private async refreshAccessToken(): Promise<boolean> {
    if (!this.refreshToken) {
      return false;
    }

    try {
      const response = await axios.post<AuthResponse>(
        `${this.api.defaults.baseURL}/auth/refresh`,
        { refreshToken: this.refreshToken },
        {
          headers: {
            'Content-Type': 'application/json',
          },
        }
      );
      
      if (response.data.success && response.data.accessToken) {
        this.setTokens(
          response.data.accessToken, 
          response.data.refreshToken,
          response.data.user,
          response.data.expiresAt
        );
        return true;
      }
      return false;
    } catch (error) {
      console.error('Token refresh failed:', error);
      return false;
    }
  }

  public setTokens(accessToken: string, refreshToken: string, user: User, expiresAt: string): void {
    this.accessToken = accessToken;
    this.refreshToken = refreshToken;
    this.currentUser = user;
    this.tokenExpiry = new Date(expiresAt);
    
    // Save to localStorage
    this.saveToLocalStorage(user, accessToken, refreshToken, expiresAt);
  }

  public clearTokens(): void {
    this.accessToken = null;
    this.refreshToken = null;
    this.currentUser = null;
    this.tokenExpiry = null;
    this.clearLocalStorage();
  }

  public isAuthenticated(): boolean {
    if (!this.accessToken || !this.tokenExpiry) {
      return false;
    }
    // Check if token is still valid (with 5 minutes buffer)
    const bufferTime = 5 * 60 * 1000; // 5 minutes
    return new Date().getTime() + bufferTime < this.tokenExpiry.getTime();
  }

  public getAccessToken(): string | null {
    return this.accessToken;
  }

  public getRefreshToken(): string | null {
    return this.refreshToken;
  }

  public getCurrentUser(): User | null {
    return this.currentUser;
  }

  public getUserFromStorage(): User | null {
    try {
      const storedData = localStorage.getItem('chat_user_data');
      if (storedData) {
        const userData: StoredUserData = JSON.parse(storedData);
        return userData.user;
      }
    } catch (error) {
      console.error('Error getting user from storage:', error);
    }
    return null;
  }

  public getTokenExpiry(): Date | null {
    return this.tokenExpiry;
  }

  public getTokenRemainingTime(): number {
    if (!this.tokenExpiry) return 0;
    return Math.max(0, this.tokenExpiry.getTime() - new Date().getTime());
  }

  // Auth endpoints
  async login(data: LoginRequest, rememberMe: boolean = false): Promise<AuthResponse> {
    try {
      const response = await this.api.post<AuthResponse>('/auth/login', data);
      
      if (response.data.success && response.data.accessToken) {
        this.setTokens(
          response.data.accessToken, 
          response.data.refreshToken,
          response.data.user,
          response.data.expiresAt
        );
        
        // Store remember me preference
        if (rememberMe) {
          localStorage.setItem('remember_me', 'true');
        } else {
          localStorage.removeItem('remember_me');
        }
      }
      
      return response.data;
    } catch (error) {
      console.error('Login error:', error);
      throw error;
    }
  }

  async register(data: RegisterRequest): Promise<AuthResponse> {
    try {
      const response = await this.api.post<AuthResponse>('/auth/register', data);
      
      if (response.data.success && response.data.accessToken) {
        this.setTokens(
          response.data.accessToken, 
          response.data.refreshToken,
          response.data.user,
          response.data.expiresAt
        );
      }
      
      return response.data;
    } catch (error) {
      console.error('Registration error:', error);
      throw error;
    }
  }

  async logout(): Promise<void> {
    try {
      if (this.accessToken) {
        await this.api.post('/auth/logout');
      }
    } catch (error) {
      console.error('Logout error:', error);
    } finally {
      this.clearTokens();
    }
  }

  async changePassword(currentPassword: string, newPassword: string, confirmNewPassword: string): Promise<ApiResponse> {
    const response = await this.api.post<ApiResponse>('/auth/change-password', {
      currentPassword,
      newPassword,
      confirmNewPassword,
    });
    return response.data;
  }

  async forgotPassword(email: string): Promise<ApiResponse> {
    const response = await this.api.post<ApiResponse>('/auth/forgot-password', { email });
    return response.data;
  }

  async resetPassword(email: string, token: string, newPassword: string, confirmNewPassword: string): Promise<ApiResponse> {
    const response = await this.api.post<ApiResponse>('/auth/reset-password', {
      email,
      token,
      newPassword,
      confirmNewPassword,
    });
    return response.data;
  }

  async updateCurrentUser(updates: Partial<User>): Promise<User | null> {
    try {
      const response = await this.api.put<ApiResponse<User>>('/users/profile', updates);
      if (response.data.success && response.data.data) {
        this.currentUser = response.data.data;
        // Update stored user data
        if (this.accessToken && this.refreshToken && this.tokenExpiry) {
          this.saveToLocalStorage(
            this.currentUser, 
            this.accessToken, 
            this.refreshToken, 
            this.tokenExpiry.toISOString()
          );
        }
        return this.currentUser;
      }
      return null;
    } catch (error) {
      console.error('Error updating current user:', error);
      throw error;
    }
  }

  // User endpoints
  async getUserById(id: number): Promise<User | null> {
    const response = await this.api.get<ApiResponse<User>>(`/users/${id}`);
    return response.data.data || null;
  }

  async searchUsers(searchTerm: string, limit: number = 20): Promise<User[]> {
    const response = await this.api.get<ApiResponse<User[]>>('/users/search', {
      params: { searchTerm, limit }
    });
    return response.data.data || [];
  }

  async updateProfile(updates: Partial<User>): Promise<User | null> {
    const response = await this.api.put<ApiResponse<User>>('/users/profile', updates);
    return response.data.data || null;
  }

  // Chat endpoints
  async getUserChats(page: number = 1, pageSize: number = 20): Promise<Chat[]> {
    const response = await this.api.get<ApiResponse<Chat[]>>('/chats', {
      params: { page, pageSize }
    });
    return response.data.data || [];
  }

  async getOrCreatePrivateChat(otherUserId: number): Promise<Chat> {
    const response = await this.api.post<ApiResponse<Chat>>('/chats/private', {
      otherUserId,
    } as CreatePrivateChatRequest);
    return response.data.data!;
  }

  async getChatMessages(chatId: number, page: number = 1, pageSize: number = 50, before?: string): Promise<Message[]> {
    const response = await this.api.get<ApiResponse<Message[]>>(`/chats/${chatId}/messages`, {
      params: { page, pageSize, before }
    });
    return response.data.data || [];
  }

  async sendMessage(chatId: number, content: string, replyToMessageId?: number): Promise<Message> {
    const response = await this.api.post<ApiResponse<Message>>('/messages', {
      chatId,
      content,
      type: MessageType.Text,
      replyToMessageId
    });
    return response.data.data!;
  }

  async editMessage(messageId: number, content: string): Promise<Message> {
    const response = await this.api.put<ApiResponse<Message>>(`/messages/${messageId}`, { content });
    return response.data.data!;
  }

  async deleteMessage(messageId: number, forEveryone: boolean = true): Promise<boolean> {
    const response = await this.api.delete<ApiResponse>(`/messages/${messageId}`, {
      params: { forEveryone }
    });
    return response.data.success;
  }

  async addReaction(messageId: number, reaction: string): Promise<boolean> {
    const response = await this.api.post<ApiResponse>(`/messages/${messageId}/reactions`, { reaction });
    return response.data.success;
  }

  async removeReaction(messageId: number): Promise<boolean> {
    const response = await this.api.delete<ApiResponse>(`/messages/${messageId}/reactions`);
    return response.data.success;
  }

  async markMessagesAsRead(chatId: number): Promise<boolean> {
    const response = await this.api.post<ApiResponse>(`/chats/${chatId}/read`);
    return response.data.success;
  }

  // Group endpoints
  async createGroup(name: string, memberIds: number[], description?: string, isPrivate: boolean = false): Promise<GroupChat> {
    const response = await this.api.post<ApiResponse<GroupChat>>('/groups', {
      name,
      description,
      memberIds,
      isPrivate
    });
    return response.data.data!;
  }

  async getUserGroups(page: number = 1, pageSize: number = 20): Promise<GroupChat[]> {
    const response = await this.api.get<ApiResponse<GroupChat[]>>('/groups', {
      params: { page, pageSize }
    });
    return response.data.data || [];
  }

  async getGroupById(groupId: number): Promise<GroupChat | null> {
    const response = await this.api.get<ApiResponse<GroupChat>>(`/groups/${groupId}`);
    return response.data.data || null;
  }

  async joinGroupByInviteCode(inviteCode: string): Promise<boolean> {
    const response = await this.api.post<ApiResponse>(`/groups/join`, { inviteCode });
    return response.data.success;
  }

  async leaveGroup(groupId: number): Promise<boolean> {
    const response = await this.api.post<ApiResponse>(`/groups/${groupId}/leave`);
    return response.data.success;
  }

  async addGroupMembers(groupId: number, memberIds: number[]): Promise<boolean> {
    const response = await this.api.post<ApiResponse>(`/groups/${groupId}/members`, { memberIds });
    return response.data.success;
  }

  async removeGroupMember(groupId: number, memberId: number): Promise<boolean> {
    const response = await this.api.delete<ApiResponse>(`/groups/${groupId}/members/${memberId}`);
    return response.data.success;
  }

  async generateInviteCode(groupId: number): Promise<string | null> {
    const response = await this.api.post<ApiResponse<{ inviteCode: string }>>(`/groups/${groupId}/invite-code`);
    return response.data.data?.inviteCode || null;
  }

  // Utility method to check auth status
  async checkAuthStatus(): Promise<boolean> {
    if (this.isAuthenticated()) {
      try {
        // Verify token is still valid with server
        const user = await this.getCurrentUser();
        return !!user;
      } catch (error) {
        console.error('Auth check failed:', error);
        this.clearTokens();
        return false;
      }
    }
    return false;
  }

  // Method to manually refresh user data
  async refreshUserData(): Promise<User | null> {
    try {
      const user = await this.getCurrentUser();
      if (user && this.accessToken && this.refreshToken && this.tokenExpiry) {
        this.saveToLocalStorage(user, this.accessToken, this.refreshToken, this.tokenExpiry.toISOString());
      }
      return user;
    } catch (error) {
      console.error('Error refreshing user data:', error);
      return null;
    }
  }
}

export default new ApiService();
