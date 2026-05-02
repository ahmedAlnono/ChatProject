import { User } from "../../services/api";

export interface Chat {
  id: string;
  type: "direct" | "group";
  name: string;
  avatar: string | undefined | null;
  participantId?: number;
  lastMessage: string;
  timestamp: string;
  unread: number;
  online?: boolean;
  memberCount?: number;
  lastMessageAt?: string;
  isMuted?: boolean;
  participants?: User[];
}
// export interface Participant {
//   id: number;
//   chatId: number;
//   userId: number;
//   joinedAt: Date;
//   lastReadAt: Date;
// }

export interface Message {
  id: string;
  senderId: string;
  senderName: string;
  senderAvatar?: string;
  content: string;
  timestamp: Date;
  status: "sending" | "sent" | "delivered" | "read";
  type?: import("../../services/api").MessageType;
  reactions?: unknown;
  replyToMessageId?: string;
  isEdited?: boolean;
  editedAt?: Date;
  isDeleted?: boolean;
  error?: boolean;
}
