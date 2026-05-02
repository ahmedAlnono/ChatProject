// components/call/VoiceCallModal.tsx
import React, { useEffect, useRef } from 'react';
import { Phone, PhoneOff, Mic, MicOff, Volume2 } from 'lucide-react';

interface VoiceCallModalProps {
  isOpen: boolean;
  type: 'incoming' | 'active' | 'connecting';
  callerName?: string;
  calleeName?: string;
  onAccept?: () => void;
  onReject?: () => void;
  onEnd?: () => void;
  remoteStream?: MediaStream | null;
  localStream?: MediaStream | null;
  callState?: string;
}

export const VoiceCallModal: React.FC<VoiceCallModalProps> = ({
  isOpen,
  type,
  callerName,
  calleeName,
  onAccept,
  onReject,
  onEnd,
  remoteStream,
  localStream,
  callState
}) => {
  const [isMuted, setIsMuted] = React.useState(false);
  const remoteAudioRef = useRef<HTMLAudioElement>(null);
  const localAudioRef = useRef<HTMLAudioElement>(null);

  useEffect(() => {
    if (remoteAudioRef.current && remoteStream) {
      remoteAudioRef.current.srcObject = remoteStream;
    }
    if (localAudioRef.current && localStream) {
      localAudioRef.current.srcObject = localStream;
    }
  }, [remoteStream, localStream]);

  if (!isOpen) return null;

  // Incoming Call UI
  if (type === 'incoming') {
    return (
      <div className="fixed inset-0 bg-black/90 z-50 flex items-center justify-center">
        <div className="bg-gradient-to-br from-gray-900 to-gray-800 rounded-2xl p-8 w-96 text-center shadow-2xl">
          <div className="w-24 h-24 bg-yellow-500 rounded-full flex items-center justify-center mx-auto mb-4 animate-pulse">
            <Phone className="w-12 h-12 text-white" />
          </div>
          
          <h2 className="text-2xl font-bold text-white mb-2">{callerName}</h2>
          <p className="text-gray-400 mb-6">Incoming voice call...</p>
          
          <div className="flex justify-center gap-6">
            <button
              onClick={onAccept}
              className="w-14 h-14 bg-green-600 rounded-full flex items-center justify-center hover:bg-green-700 transition-all transform hover:scale-105"
            >
              <Phone className="w-6 h-6 text-white" />
            </button>
            <button
              onClick={onReject}
              className="w-14 h-14 bg-red-600 rounded-full flex items-center justify-center hover:bg-red-700 transition-all transform hover:scale-105"
            >
              <PhoneOff className="w-6 h-6 text-white" />
            </button>
          </div>
        </div>
      </div>
    );
  }

  // Active Call UI
  return (
    <div className="fixed inset-0 bg-black/90 z-50 flex items-center justify-center">
      <audio ref={remoteAudioRef} autoPlay playsInline />
      <audio ref={localAudioRef} autoPlay muted playsInline />
      
      <div className="bg-gradient-to-br from-gray-900 to-gray-800 rounded-2xl p-8 w-96 text-center shadow-2xl">
        <div className={`w-24 h-24 rounded-full flex items-center justify-center mx-auto mb-4 transition-all duration-300 ${
          callState === 'connected' 
            ? 'bg-green-500 animate-pulse' 
            : 'bg-yellow-500 animate-pulse'
        }`}>
          {callState === 'connected' ? (
            <Volume2 className="w-12 h-12 text-white" />
          ) : (
            <Phone className="w-12 h-12 text-white" />
          )}
        </div>
        
        <h2 className="text-2xl font-bold text-white mb-2">{calleeName}</h2>
        
        <p className="text-gray-400 mb-6">
          {callState === 'connected' ? 'Connected' : 'Connecting...'}
        </p>
        
        <div className="flex justify-center gap-6">
          {callState === 'connected' && (
            <button
              onClick={() => setIsMuted(!isMuted)}
              className={`w-14 h-14 rounded-full flex items-center justify-center transition-all transform hover:scale-105 ${
                isMuted ? 'bg-yellow-600' : 'bg-gray-700'
              }`}
            >
              {isMuted ? <MicOff className="w-6 h-6 text-white" /> : <Mic className="w-6 h-6 text-white" />}
            </button>
          )}
          
          <button
            onClick={onEnd}
            className="w-14 h-14 bg-red-600 rounded-full flex items-center justify-center hover:bg-red-700 transition-all transform hover:scale-105"
          >
            <PhoneOff className="w-6 h-6 text-white" />
          </button>
        </div>
        
        {callState === 'connected' && <CallTimer />}
      </div>
    </div>
  );
};

// Call timer component
const CallTimer: React.FC = () => {
  const [duration, setDuration] = React.useState(0);

  React.useEffect(() => {
    const interval = setInterval(() => setDuration(prev => prev + 1), 1000);
    return () => clearInterval(interval);
  }, []);

  const formatTime = (seconds: number) => {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins.toString().padStart(2, '0')}:${secs.toString().padStart(2, '0')}`;
  };

  return <p className="text-sm text-gray-500 mt-4">{formatTime(duration)}</p>;
};