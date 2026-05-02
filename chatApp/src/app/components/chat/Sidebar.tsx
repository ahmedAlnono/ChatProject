import { useEffect, useState } from "react";
import { motion, AnimatePresence } from "motion/react";
import {
  Search,
  MessageCircle,
  Users,
  Plus,
  Settings,
  LogOut,
  Moon,
  Sun,
  X,
} from "lucide-react";
import { Chat } from "./types";
import ChatListItem from "./ChatListItem";
import { User } from "../../services/api";

interface SidebarProps {
  chats: Chat[];
  activeChat: Chat | null;
  onSelectChat: (chat: Chat) => void;
  onLogout: () => void;
  isOpen: boolean;
  onToggle: () => void;
  theme?: string;
  onThemeToggle: () => void;
  onlineUsers?: Set<number>;
  onSearchUsers: (searchTerm: string) => Promise<User[]>;
  onStartDirectChat: (user: User) => Promise<void>;
}

export default function Sidebar({
  chats,
  activeChat,
  onSelectChat,
  onLogout,
  isOpen,
  onToggle,
  theme,
  onThemeToggle,
  onSearchUsers,
  onStartDirectChat,
}: SidebarProps) {
  const [searchQuery, setSearchQuery] = useState("");
  const [activeTab, setActiveTab] = useState<"direct" | "groups">("direct");
  const [isNewChatOpen, setIsNewChatOpen] = useState(false);
  const [newChatSearch, setNewChatSearch] = useState("");
  const [users, setUsers] = useState<User[]>([]);
  const [isSearchingUsers, setIsSearchingUsers] = useState(false);
  const [isStartingChatWithUserId, setIsStartingChatWithUserId] = useState<number | null>(null);

  const filteredChats = chats.filter((chat) => {
    const matchesSearch = chat.name
      .toLowerCase()
      .includes(searchQuery.toLowerCase());
    const matchesTab =
      activeTab === "direct" ? chat.type === "direct" : chat.type === "group";
    return matchesSearch && matchesTab;
  });

  useEffect(() => {
    if (!isNewChatOpen || activeTab !== "direct") return;

    const timeout = setTimeout(async () => {
      setIsSearchingUsers(true);
      try {
        const results = await onSearchUsers(newChatSearch.trim());
        setUsers(results);
      } finally {
        setIsSearchingUsers(false);
      }
    }, 250);

    return () => clearTimeout(timeout);
  }, [isNewChatOpen, activeTab, newChatSearch, onSearchUsers]);

  const handleOpenNewChat = () => {
    if (activeTab !== "direct") return;
    setIsNewChatOpen(true);
    setNewChatSearch("");
  };

  const handleStartDirectChat = async (user: User) => {
    setIsStartingChatWithUserId(user.id);
    try {
      await onStartDirectChat(user);
      setIsNewChatOpen(false);
      setNewChatSearch("");
    } finally {
      setIsStartingChatWithUserId(null);
    }
  };

  return (
    <>
      {/* Mobile Overlay */}
      <AnimatePresence>
        {isOpen && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            onClick={onToggle}
            className="fixed inset-0 bg-black/50 z-40 md:hidden"
          />
        )}
      </AnimatePresence>

      {/* Sidebar */}
      <motion.aside
        initial={false}
        animate={{ x: isOpen ? 0 : -320 }}
        transition={{ type: "spring", damping: 25, stiffness: 200 }}
        className="fixed md:relative w-80 h-full bg-sidebar border-r border-sidebar-border z-50 flex flex-col"
      >
        {/* Header - User Profile */}
        <div className="p-4 border-b border-sidebar-border">
          <div className="flex items-center justify-between mb-4">
            <div className="flex items-center gap-3">
              <div className="relative">
                <img
                  src="https://i.pravatar.cc/150?img=33"
                  alt="Your profile"
                  className="w-10 h-10 rounded-full ring-2 ring-purple-500"
                />
                <div className="absolute bottom-0 right-0 w-3 h-3 bg-green-500 rounded-full border-2 border-sidebar" />
              </div>
              <div>
                <h3 className="font-medium text-sidebar-foreground">You</h3>
                <p className="text-xs text-muted-foreground">Online</p>
              </div>
            </div>
            <div className="flex items-center gap-1">
              <button
                onClick={onThemeToggle}
                className="p-2 hover:bg-sidebar-accent rounded-lg transition-colors"
                title="Toggle theme"
              >
                {theme === "dark" ? (
                  <Sun className="w-5 h-5 text-sidebar-foreground" />
                ) : (
                  <Moon className="w-5 h-5 text-sidebar-foreground" />
                )}
              </button>
              <button
                className="p-2 hover:bg-sidebar-accent rounded-lg transition-colors"
                title="Settings"
              >
                <Settings className="w-5 h-5 text-sidebar-foreground" />
              </button>
              <button
                onClick={onLogout}
                className="p-2 hover:bg-red-500/10 rounded-lg transition-colors text-red-500"
                title="Logout"
              >
                <LogOut className="w-5 h-5" />
              </button>
            </div>
          </div>

          {/* Search Bar */}
          <div className="relative">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground" />
            <input
              type="text"
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="Search chats..."
              className="w-full pl-10 pr-4 py-2 bg-sidebar-accent rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-purple-500/50 transition-all"
            />
          </div>
        </div>

        {/* Tabs */}
        <div className="flex border-b border-sidebar-border">
          <button
            onClick={() => setActiveTab("direct")}
            className={`flex-1 flex items-center justify-center gap-2 px-4 py-3 text-sm font-medium transition-colors relative ${
              activeTab === "direct"
                ? "text-sidebar-primary"
                : "text-muted-foreground hover:text-sidebar-foreground"
            }`}
          >
            <MessageCircle className="w-4 h-4" />
            Direct Messages
            {activeTab === "direct" && (
              <motion.div
                layoutId="activeTab"
                className="absolute bottom-0 left-0 right-0 h-0.5 bg-gradient-to-r from-purple-600 to-blue-600"
              />
            )}
          </button>
          <button
            onClick={() => setActiveTab("groups")}
            className={`flex-1 flex items-center justify-center gap-2 px-4 py-3 text-sm font-medium transition-colors relative ${
              activeTab === "groups"
                ? "text-sidebar-primary"
                : "text-muted-foreground hover:text-sidebar-foreground"
            }`}
          >
            <Users className="w-4 h-4" />
            Groups
            {activeTab === "groups" && (
              <motion.div
                layoutId="activeTab"
                className="absolute bottom-0 left-0 right-0 h-0.5 bg-gradient-to-r from-purple-600 to-blue-600"
              />
            )}
          </button>
        </div>

        {/* Chat List */}
        <div className="flex-1 overflow-y-auto">
          <AnimatePresence mode="wait">
            {filteredChats.length > 0 ? (
              <motion.div
                key={activeTab}
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                transition={{ duration: 0.2 }}
              >
                {filteredChats.map((chat) => (
                  <ChatListItem
                    key={chat.id}
                    chat={chat}
                    isActive={activeChat?.id === chat.id}
                    onClick={() => onSelectChat(chat)}
                  />
                ))}
              </motion.div>
            ) : (
              <div className="flex items-center justify-center h-32 text-muted-foreground text-sm">
                No chats found
              </div>
            )}
          </AnimatePresence>
        </div>

        {/* New Chat Button */}
        <div className="p-4 border-t border-sidebar-border">
          <motion.button
            whileHover={{ scale: 1.02 }}
            whileTap={{ scale: 0.98 }}
            onClick={handleOpenNewChat}
            className="w-full flex items-center justify-center gap-2 px-4 py-3 bg-gradient-to-r from-purple-600 to-blue-600 text-white rounded-xl shadow-lg hover:shadow-xl transition-all"
          >
            <Plus className="w-5 h-5" />
            <span>New {activeTab === "direct" ? "Chat" : "Group"}</span>
          </motion.button>
        </div>

        {isNewChatOpen && activeTab === "direct" && (
          <div className="absolute inset-0 bg-sidebar z-20 flex flex-col">
            <div className="p-4 border-b border-sidebar-border flex items-center justify-between">
              <h3 className="text-sidebar-foreground font-semibold">Start New Chat</h3>
              <button
                onClick={() => setIsNewChatOpen(false)}
                className="p-2 hover:bg-sidebar-accent rounded-lg transition-colors"
              >
                <X className="w-5 h-5 text-sidebar-foreground" />
              </button>
            </div>

            <div className="p-4 border-b border-sidebar-border">
              <div className="relative">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-muted-foreground" />
                <input
                  type="text"
                  value={newChatSearch}
                  onChange={(e) => setNewChatSearch(e.target.value)}
                  placeholder="Search users by name..."
                  className="w-full pl-10 pr-4 py-2 bg-sidebar-accent rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-purple-500/50 transition-all"
                />
              </div>
            </div>

            <div className="flex-1 overflow-y-auto">
              {isSearchingUsers ? (
                <div className="h-28 flex items-center justify-center text-sm text-muted-foreground">
                  Searching users...
                </div>
              ) : users.length === 0 ? (
                <div className="h-28 flex items-center justify-center text-sm text-muted-foreground">
                  No users found
                </div>
              ) : (
                <div className="p-2">
                  {users.map((user) => (
                    <button
                      key={user.id}
                      onClick={() => handleStartDirectChat(user)}
                      disabled={isStartingChatWithUserId === user.id}
                      className="w-full flex items-center gap-3 p-3 rounded-lg hover:bg-sidebar-accent text-left transition-colors disabled:opacity-60"
                    >
                      <div className="relative">
                        <img
                          src={user.avatarUrl || `https://i.pravatar.cc/150?u=${user.id}`}
                          alt={user.username}
                          className="w-10 h-10 rounded-full"
                        />
                        {user.isOnline && (
                          <div className="absolute bottom-0 right-0 w-3 h-3 bg-green-500 rounded-full border-2 border-sidebar" />
                        )}
                      </div>
                      <div className="min-w-0">
                        <p className="text-sm font-medium text-sidebar-foreground truncate">{user.username}</p>
                        <p className="text-xs text-muted-foreground truncate">{user.email}</p>
                      </div>
                    </button>
                  ))}
                </div>
              )}
            </div>
          </div>
        )}

        {/* Close button for mobile */}
        <button
          onClick={onToggle}
          className="absolute top-4 right-4 p-2 hover:bg-sidebar-accent rounded-lg md:hidden"
        >
          <X className="w-5 h-5 text-sidebar-foreground" />
        </button>
      </motion.aside>
    </>
  );
}
