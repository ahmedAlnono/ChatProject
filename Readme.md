Here's a comprehensive README.md for your complete Chat Application project:

```markdown
# 💬 Real-Time Chat Application

A full-featured real-time chat application with voice calling capabilities, built with .NET Core WebAPI, SignalR, React, and WebRTC.

## ✨ Features

### Core Features
- 🔐 **Authentication & Authorization** - JWT-based secure authentication
- 💬 **Real-time Messaging** - Instant message delivery using SignalR
- 👥 **Private & Group Chats** - One-on-one conversations and group discussions
- 📎 **File Sharing** - Send images, documents, and media files
- 😊 **Message Reactions** - React to messages with emojis
- ✏️ **Edit & Delete Messages** - Modify or remove sent messages
- 📨 **Reply to Messages** - Threaded conversations
- 🔔 **Push Notifications** - Real-time notifications for new messages

### Voice & Video Features (WebRTC)
- 📞 **Voice Calling** - High-quality peer-to-peer audio calls
- 🎤 **Mute/Unmute** - Control your microphone during calls
- 📱 **Call Management** - Accept, reject, and end calls
- 🔔 **Incoming Call Notifications** - Real-time call alerts
- 🕐 **Call Timer** - Track call duration

### User Features
- 👤 **User Profiles** - Custom avatars and status
- 🟢 **Online Status** - Real-time user presence indicators
- ⌨️ **Typing Indicators** - See when others are typing
- 🔍 **Search Users** - Find and start conversations
- 📊 **Message Statistics** - Track your messaging activity
- 🔒 **Block Users** - Privacy controls

### Group Features
- 👥 **Create Groups** - Start group conversations
- 👋 **Add/Remove Members** - Manage group participants
- ⭐ **Member Roles** - Admins, moderators, and members
- 🔗 **Invite Links** - Share joinable group links
- 🔇 **Mute Groups** - Silence notifications

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     Frontend (React)                        │
│  ├── Components (Chat, Sidebar, MessageBubble)             │
│  ├── Services (API, SignalR, WebRTC)                       │
│  └── Context (Auth, Chat, Theme)                           │
├─────────────────────────────────────────────────────────────┤
│                    Backend (.NET Core)                      │
│  ├── Controllers (Auth, Chats, Groups, Messages, Users)    │
│  ├── Hubs (ChatHub for SignalR)                            │
│  ├── Services (JWT, ConnectionManager, CallManager)        │
│  └── Database (PostgreSQL/SQL Server)                      │
├─────────────────────────────────────────────────────────────┤
│                    Real-time Layer                          │
│  ├── SignalR (WebSocket for instant messaging)             │
│  └── WebRTC (P2P for voice/video calls)                    │
└─────────────────────────────────────────────────────────────┘
```

## 🛠️ Tech Stack

### Backend
- **.NET 8/9** - Modern C# framework
- **Entity Framework Core** - ORM for database operations
- **PostgreSQL/SQL Server** - Database
- **SignalR** - Real-time WebSocket communication
- **JWT** - Authentication tokens
- **Swagger** - API documentation

### Frontend
- **React 18** - UI framework
- **TypeScript** - Type safety
- **Tailwind CSS** - Styling
- **Next.js** - React framework
- **SignalR Client** - Real-time client
- **WebRTC** - Peer-to-peer audio/video
- **Axios** - HTTP client
- **Lucide React** - Icons

## 📋 Prerequisites

- **Node.js** 18+ or Bun
- **.NET 8/9 SDK**
- **PostgreSQL** 14+ or SQL Server
- **Git**

## 🚀 Installation

### 1. Clone the Repository

```bash
git clone https://github.com/ahmedAlnono/ChatProject.git
cd ChatProject
```

### 2. Backend Setup

```bash
cd ChatApi

# Restore dependencies
dotnet restore

# Update database connection string in appsettings.json
# Configure your database (PostgreSQL or SQL Server)

# Apply migrations
dotnet ef database update

# Run the backend
dotnet run
```

Backend will run at: `http://localhost:5025` | `https://localhost:7001`

### 3. Frontend Setup

```bash
cd ../chatApp

# Install dependencies (using bun or npm)
bun install
# or
npm install

# Create .env file
echo "VITE_API_URL=http://localhost:5025/api" > .env
echo "VITE_SIGNALR_URL=http://localhost:5025/chatHub" >> .env

# Run the frontend
bun dev
# or
npm run dev
```

Frontend will run at: `http://localhost:5173`

## 📁 Project Structure

```
ChatProject/
├── ChatApi/                    # Backend .NET Application
│   ├── Controllers/           # API endpoints
│   │   ├── AuthController.cs
│   │   ├── ChatsController.cs
│   │   ├── GroupsController.cs
│   │   ├── MessagesController.cs
│   │   └── UsersController.cs
│   ├── Hubs/                  # SignalR hubs
│   │   └── ChatHub.cs
│   ├── Services/              # Business logic
│   │   ├── Implementations/
│   │   └── Interfaces/
│   ├── Models/                # Data models
│   ├── Data/                  # Database context
│   └── Program.cs             # Application entry point
│
├── chatApp/                   # Frontend React Application
│   ├── src/
│   │   ├── components/        # React components
│   │   │   ├── auth/         # Login/Register
│   │   │   ├── chat/         # Chat interface
│   │   │   └── ui/           # UI components
│   │   ├── contexts/         # React contexts
│   │   ├── services/         # API, SignalR, WebRTC
│   │   └── hooks/            # Custom hooks
│   └── public/               # Static assets
│
└── README.md
```

## 🔧 Configuration

### Backend (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=ChatDb;Username=postgres;Password=yourpassword"
  },
  "JwtSettings": {
    "SecretKey": "your-super-secret-key-at-least-32-chars",
    "Issuer": "ChatApi",
    "Audience": "ChatAppUsers",
    "ExpirationMinutes": 60
  },
  "AllowedOrigins": [
    "http://localhost:5173",
    "http://localhost:3000"
  ]
}
```

### Frontend (.env)

```env
VITE_API_URL=http://localhost:5025/api
VITE_SIGNALR_URL=http://localhost:5025/chatHub
```

## 📡 API Endpoints

### Authentication
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/register` | Register new user |
| POST | `/api/auth/login` | Login user |
| POST | `/api/auth/refresh` | Refresh token |
| POST | `/api/auth/logout` | Logout user |

### Chats
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/chats` | Get user chats |
| GET | `/api/chats/{id}/messages` | Get chat messages |
| POST | `/api/chats/private` | Create private chat |
| POST | `/api/chats/{id}/read` | Mark messages as read |

### Groups
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/groups` | Get user groups |
| POST | `/api/groups` | Create group |
| POST | `/api/groups/{id}/members` | Add members |
| POST | `/api/groups/join` | Join by invite |

### Messages
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/messages` | Send message |
| PUT | `/api/messages/{id}` | Edit message |
| DELETE | `/api/messages/{id}` | Delete message |
| POST | `/api/messages/{id}/reactions` | Add reaction |

### Users
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/users/me` | Get current user |
| GET | `/api/users/search` | Search users |
| PUT | `/api/users/profile` | Update profile |

## 🔌 SignalR Events

### Client → Server
| Method | Description |
|--------|-------------|
| `SendPrivateMessage` | Send private message |
| `SendGroupMessage` | Send group message |
| `Typing` | Send typing indicator |
| `InitiateAudioCall` | Start voice call |
| `AcceptCall` | Accept incoming call |
| `RejectCall` | Reject incoming call |
| `EndCall` | End ongoing call |

### Server → Client
| Event | Description |
|-------|-------------|
| `ReceivePrivateMessage` | New private message |
| `ReceiveGroupMessage` | New group message |
| `UserTyping` | Typing indicator |
| `IncomingAudioCall` | Incoming call |
| `CallAccepted` | Call accepted |
| `CallRejected` | Call rejected |
| `CallEnded` | Call ended |
| `OnlineUsers` | Users online list |

## 🎯 Key Features Implementation

### Real-time Messaging
- SignalR WebSocket connection
- Message delivery receipts
- Read receipts
- Offline message queuing

### Voice Calls (WebRTC)
- Peer-to-peer audio streaming
- STUN/TURN server configuration
- ICE candidate exchange
- Call state management

### Authentication
- JWT token-based auth
- Refresh token rotation
- Secure password hashing (bcrypt)

## 🧪 Testing

```bash
# Backend tests
cd ChatApi
dotnet test

# Frontend tests
cd chatApp
npm test
```

## 📦 Deployment

### Backend Deployment (Production)

```bash
# Build for production
dotnet publish -c Release -o ./publish

# Run with production settings
dotnet ./publish/ChatApi.dll --urls "http://*:5000"
```

### Frontend Deployment

```bash
# Build for production
npm run build

# Serve the build folder with any static server
npx serve -s dist
```

## 🔒 Environment Variables for Production

```env
# Backend
ASPNETCORE_ENVIRONMENT=Production
JWT_SECRET_KEY=your-production-secret-key
DB_CONNECTION_STRING=your-production-db

# Frontend
VITE_API_URL=https://yourdomain.com/api
VITE_SIGNALR_URL=https://yourdomain.com/chatHub
```

## 🐛 Troubleshooting

### Common Issues

1. **CORS Errors**: Make sure allowed origins include your frontend URL
2. **SignalR Connection Failed**: Check WebSocket support and CORS credentials
3. **WebRTC Not Working**: Ensure HTTPS (or localhost) and microphone permissions
4. **Database Migrations**: Run `dotnet ef database update` if model changed

### Debug Commands

```bash
# Check SignalR connection
dotnet watch run --verbose

# Frontend debug
npm run dev -- --debug
```

## 📈 Future Enhancements

- [ ] Video calling support
- [ ] End-to-end encryption
- [ ] Message search functionality
- [ ] Custom themes
- [ ] Mobile apps (React Native)
- [ ] Voice message recording
- [ ] Message pinning in groups
- [ ] Admin dashboard
- [ ] Message scheduling
- [ ] Bot integration

## 🤝 Contributing

Contributions are welcome! Please follow these steps:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit changes (`git commit -m 'Add AmazingFeature'`)
4. Push to branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see [LICENSE](LICENSE) file for details.

## 👥 Authors

- **Ahmed Alnono** - *Initial work* - [GitHub](https://github.com/ahmedAlnono)

## 🙏 Acknowledgments

- SignalR for real-time communication
- WebRTC for peer-to-peer audio
- Tailwind CSS for styling
- All open-source contributors

```
MIT License

Copyright (c) 2024 Ahmed Alnono

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction...
```

---

## 📞 Support

For issues or questions:
- Open an [issue](https://github.com/ahmedAlnono/ChatProject/issues)
- Contact: [your-email@example.com]

---

**Built with ❤️ using .NET, React, and SignalR**
```

This README provides comprehensive documentation for your chat application, including setup instructions, architecture, API documentation, and feature explanations.