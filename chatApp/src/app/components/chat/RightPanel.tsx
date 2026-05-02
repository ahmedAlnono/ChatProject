import { motion } from 'motion/react';
import { X, Phone, Video, Bell, BellOff, Users, Image, File, Link } from 'lucide-react';
import { Chat } from './types';

interface RightPanelProps {
  chat: Chat;
  onClose: () => void;
}

const mockMedia = [
  'https://images.unsplash.com/photo-1682687220742-aba13b6e50ba?w=150&h=150&fit=crop',
  'https://images.unsplash.com/photo-1682687221038-404cb8830901?w=150&h=150&fit=crop',
  'https://images.unsplash.com/photo-1682687221080-5cb261c645cb?w=150&h=150&fit=crop',
  'https://images.unsplash.com/photo-1682687220063-4742bd7fd538?w=150&h=150&fit=crop',
  'https://images.unsplash.com/photo-1682687220199-d0124f48f95b?w=150&h=150&fit=crop',
  'https://images.unsplash.com/photo-1682687221248-3116ba6ead62?w=150&h=150&fit=crop',
];

const mockFiles = [
  { name: 'Project_Proposal.pdf', size: '2.4 MB', type: 'PDF' },
  { name: 'Design_Mockups.fig', size: '5.1 MB', type: 'Figma' },
  { name: 'Meeting_Notes.docx', size: '1.2 MB', type: 'Word' },
];

const mockMembers = [
  { id: '1', name: 'Sarah Johnson', avatar: 'https://i.pravatar.cc/150?img=1', role: 'Admin' },
  { id: '2', name: 'Mike Chen', avatar: 'https://i.pravatar.cc/150?img=13', role: 'Member' },
  { id: '3', name: 'Emma Wilson', avatar: 'https://i.pravatar.cc/150?img=5', role: 'Member' },
  { id: '4', name: 'David Lee', avatar: 'https://i.pravatar.cc/150?img=12', role: 'Member' },
];

export default function RightPanel({ chat, onClose }: RightPanelProps) {
  return (
    <motion.aside
      initial={{ x: 320 }}
      animate={{ x: 0 }}
      exit={{ x: 320 }}
      transition={{ type: 'spring', damping: 25, stiffness: 200 }}
      className="w-80 h-full bg-card border-l border-border flex flex-col overflow-y-auto"
    >
      {/* Header */}
      <div className="p-4 border-b border-border flex items-center justify-between sticky top-0 bg-card z-10">
        <h3 className="font-semibold text-foreground">Chat Info</h3>
        <button
          onClick={onClose}
          className="p-2 hover:bg-accent rounded-lg transition-colors"
        >
          <X className="w-5 h-5" />
        </button>
      </div>

      {/* Profile Section */}
      <div className="p-6 border-b border-border text-center">
        {chat.type === 'direct' && chat.avatar ? (
          <div className="relative inline-block mb-4">
            <img
              src={chat.avatar}
              alt={chat.name}
              className="w-24 h-24 rounded-full object-cover mx-auto"
            />
            {chat.online && (
              <div className="absolute bottom-2 right-2 w-5 h-5 bg-green-500 rounded-full border-4 border-card" />
            )}
          </div>
        ) : (
          <div className="w-24 h-24 rounded-full bg-gradient-to-br from-purple-600 to-blue-600 flex items-center justify-center mx-auto mb-4">
            <Users className="w-12 h-12 text-white" />
          </div>
        )}
        <h3 className="font-semibold text-lg text-foreground mb-1">{chat.name}</h3>
        {chat.type === 'direct' ? (
          <p className="text-sm text-muted-foreground">
            {chat.online ? 'Active now' : 'Offline'}
          </p>
        ) : (
          <p className="text-sm text-muted-foreground">
            {chat.memberCount} members
          </p>
        )}

        {/* Action Buttons */}
        <div className="flex gap-2 mt-4">
          <button className="flex-1 flex items-center justify-center gap-2 px-4 py-2 bg-secondary hover:bg-accent rounded-lg transition-colors">
            <Phone className="w-4 h-4" />
            <span className="text-sm">Call</span>
          </button>
          <button className="flex-1 flex items-center justify-center gap-2 px-4 py-2 bg-secondary hover:bg-accent rounded-lg transition-colors">
            <Video className="w-4 h-4" />
            <span className="text-sm">Video</span>
          </button>
        </div>
      </div>

      {/* Options */}
      <div className="border-b border-border">
        <button className="w-full px-6 py-3 flex items-center justify-between hover:bg-accent transition-colors">
          <div className="flex items-center gap-3">
            <Bell className="w-5 h-5 text-muted-foreground" />
            <span className="text-sm">Notifications</span>
          </div>
          <div className="text-xs text-muted-foreground">On</div>
        </button>
      </div>

      {/* Members (for group chats) */}
      {chat.type === 'group' && (
        <div className="border-b border-border">
          <div className="px-6 py-3 flex items-center justify-between">
            <h4 className="text-sm font-medium text-foreground">Members</h4>
            <button className="text-xs text-purple-400 hover:text-purple-300">
              Add
            </button>
          </div>
          <div className="px-6 pb-3 space-y-2">
            {mockMembers.map((member) => (
              <div key={member.id} className="flex items-center gap-3 py-2">
                <img
                  src={member.avatar}
                  alt={member.name}
                  className="w-10 h-10 rounded-full object-cover"
                />
                <div className="flex-1 min-w-0">
                  <p className="text-sm font-medium text-foreground truncate">
                    {member.name}
                  </p>
                  <p className="text-xs text-muted-foreground">{member.role}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Shared Media */}
      <div className="border-b border-border">
        <div className="px-6 py-3 flex items-center justify-between">
          <h4 className="text-sm font-medium text-foreground">Shared Media</h4>
          <button className="text-xs text-purple-400 hover:text-purple-300">
            See all
          </button>
        </div>
        <div className="px-6 pb-3">
          <div className="grid grid-cols-3 gap-2">
            {mockMedia.map((src, i) => (
              <motion.div
                key={i}
                whileHover={{ scale: 1.05 }}
                className="aspect-square rounded-lg overflow-hidden bg-secondary cursor-pointer"
              >
                <img
                  src={src}
                  alt={`Media ${i + 1}`}
                  className="w-full h-full object-cover"
                />
              </motion.div>
            ))}
          </div>
        </div>
      </div>

      {/* Shared Files */}
      <div className="border-b border-border">
        <div className="px-6 py-3 flex items-center justify-between">
          <h4 className="text-sm font-medium text-foreground">Shared Files</h4>
          <button className="text-xs text-purple-400 hover:text-purple-300">
            See all
          </button>
        </div>
        <div className="px-6 pb-3 space-y-2">
          {mockFiles.map((file, i) => (
            <motion.div
              key={i}
              whileHover={{ x: 4 }}
              className="flex items-center gap-3 p-2 rounded-lg hover:bg-accent transition-colors cursor-pointer"
            >
              <div className="w-10 h-10 rounded-lg bg-gradient-to-br from-purple-600 to-blue-600 flex items-center justify-center">
                <File className="w-5 h-5 text-white" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-sm font-medium text-foreground truncate">
                  {file.name}
                </p>
                <p className="text-xs text-muted-foreground">
                  {file.type} • {file.size}
                </p>
              </div>
            </motion.div>
          ))}
        </div>
      </div>

      {/* Danger Zone */}
      <div className="px-6 py-3">
        <button className="w-full py-2 text-sm text-red-500 hover:bg-red-500/10 rounded-lg transition-colors">
          {chat.type === 'group' ? 'Leave Group' : 'Block User'}
        </button>
      </div>
    </motion.aside>
  );
}
