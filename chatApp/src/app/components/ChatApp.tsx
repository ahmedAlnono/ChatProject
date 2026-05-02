// ChatApp.tsx or App.tsx
import { useState, useEffect } from "react";
import { ThemeProvider } from "next-themes";
import { Toaster } from "react-hot-toast";
import Login from "./auth/Login";
import Register from "./auth/Register";
import ChatDashboard from "./chat/ChatDashboard";
import { ChatProvider } from "../context/ChatContext";
import apiService from "../services/api";
import signalRService from "../services/signalr";

export default function ChatApp() {
  const [currentView, setCurrentView] = useState<"login" | "register" | "chat">(
    "login",
  );
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Check for existing session on mount
  useEffect(() => {
    const checkAuth = async () => {
      setIsLoading(true);
      try {
        // Check if user has stored credentials
        if (apiService.isAuthenticated()) {
          // Verify token is still valid with server
          const isValid = await apiService.checkAuthStatus();
          
          if (isValid) {
            // Get fresh user data
            const user = await apiService.getCurrentUser();
            if (user) {
              setIsAuthenticated(true);
              setCurrentView("chat");
              
              // Start SignalR connection
              const connected = await signalRService.start();
              if (!connected) {
                console.warn("Failed to connect to SignalR");
              }
            } else {
              // Invalid session, clear everything
              apiService.clearTokens();
              setIsAuthenticated(false);
            }
          } else {
            // Token expired or invalid
            apiService.clearTokens();
            setIsAuthenticated(false);
          }
        }
      } catch (error) {
        console.error("Auth check error:", error);
        apiService.clearTokens();
        setIsAuthenticated(false);
      } finally {
        setIsLoading(false);
      }
    };

    checkAuth();

    // Cleanup on unmount
    return () => {
      // Don't disconnect here, we want to keep connection if user refreshes
      // signalRService.setupHandlers();
    };
  }, []);

  const handleLogin = async () => {
    try {
      setIsLoading(true);
      setError(null);
      
      // Get current user after login
      const user = await apiService.getCurrentUser();
      if (user) {
        setIsAuthenticated(true);
        setCurrentView("chat");
        
        // Start SignalR connection
        const connected = await signalRService.start();
        if (!connected) {
          setError("Connected but real-time features may be limited");
        }
      } else {
        throw new Error("Failed to get user data");
      }
    } catch (err: any) {
      console.error("Login error:", err);
      setError(err.message || "Failed to login");
      // Clear any partial auth state
      apiService.clearTokens();
      setIsAuthenticated(false);
    } finally {
      setIsLoading(false);
    }
  };

  const handleRegister = async () => {
    try {
      setIsLoading(true);
      setError(null);
      
      // Get current user after registration
      const user = await apiService.getCurrentUser();
      if (user) {
        setIsAuthenticated(true);
        setCurrentView("chat");
        
        // Start SignalR connection
        const connected = await signalRService.start();
        if (!connected) {
          setError("Connected but real-time features may be limited");
        }
      } else {
        throw new Error("Failed to get user data");
      }
    } catch (err: any) {
      console.error("Registration error:", err);
      setError(err.message || "Failed to register");
      // Clear any partial auth state
      apiService.clearTokens();
      setIsAuthenticated(false);
    } finally {
      setIsLoading(false);
    }
  };

  const handleLogout = async () => {
    try {
      setIsLoading(true);
      
      // Stop SignalR connection
      await signalRService.stop();
      
      // Clear API tokens
      await apiService.logout();
      
      // Reset state
      setIsAuthenticated(false);
      setCurrentView("login");
      setError(null);
    } catch (err) {
      console.error("Logout error:", err);
      // Still clear local state even if server logout fails
      apiService.clearTokens();
      setIsAuthenticated(false);
      setCurrentView("login");
    } finally {
      setIsLoading(false);
    }
  };

  const handleError = (message: string) => {
    setError(message);
    // Auto-clear error after 5 seconds
    setTimeout(() => setError(null), 5000);
  };

  // Show loading screen while checking authentication
  if (isLoading) {
    return (
      <ThemeProvider attribute="class" defaultTheme="dark" enableSystem={false}>
        <div className="min-h-screen w-full bg-background text-foreground flex items-center justify-center">
          <div className="text-center">
            <div className="w-16 h-16 border-4 border-purple-500 border-t-transparent rounded-full animate-spin mx-auto mb-4" />
            <p className="text-muted-foreground">Loading...</p>
          </div>
        </div>
      </ThemeProvider>
    );
  }

  return (
    <ThemeProvider attribute="class" defaultTheme="dark" enableSystem={false}>
      <div className="min-h-screen w-full bg-background text-foreground">
        {/* Toast notifications container */}
        <Toaster 
          position="top-right"
          toastOptions={{
            duration: 4000,
            style: {
              background: '#1f2937',
              color: '#fff',
              borderRadius: '12px',
            },
            success: {
              iconTheme: {
                primary: '#10b981',
                secondary: '#fff',
              },
            },
            error: {
              iconTheme: {
                primary: '#ef4444',
                secondary: '#fff',
              },
            },
          }}
        />
        
        {/* Global error toast */}
        {error && (
          <div className="fixed top-4 left-1/2 transform -translate-x-1/2 z-50 animate-in slide-in-from-top duration-300">
            <div className="bg-red-500/90 backdrop-blur-sm text-white px-6 py-3 rounded-xl shadow-lg flex items-center gap-3">
              <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
              <span>{error}</span>
              <button 
                onClick={() => setError(null)}
                className="ml-4 hover:text-gray-200 transition-colors"
              >
                <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>
          </div>
        )}

        {/* Conditional rendering based on auth state */}
        {!isAuthenticated && currentView === "login" && (
          <Login
            onLogin={handleLogin}
            onSwitchToRegister={() => {
              setCurrentView("register");
              setError(null);
            }}
            onError={handleError}
          />
        )}
        
        {!isAuthenticated && currentView === "register" && (
          <Register
            onRegister={handleRegister}
            onSwitchToLogin={() => {
              setCurrentView("login");
              setError(null);
            }}
            onError={handleError}
          />
        )}
        
        {isAuthenticated && currentView === "chat" && (
          <ChatProvider>
            <ChatDashboard 
              onLogout={handleLogout}
            />
          </ChatProvider>
        )}
      </div>
    </ThemeProvider>
  );
}