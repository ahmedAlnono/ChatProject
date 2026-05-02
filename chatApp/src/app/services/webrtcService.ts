// services/webrtcService.ts
import signalRService from "./signalr";
import apiService from "./api";

export interface CallConfig {
  audio: boolean;
  video: boolean;
}

export type CallState = "idle" | "calling" | "ringing" | "connected" | "ended";

class WebRTCService {
  private peerConnection: RTCPeerConnection | null = null;
  private localStream: MediaStream | null = null;
  private remoteStream: MediaStream | null = null;
  private currentCallId: string | null = null;
  private currentCallState: CallState = "idle";

  // Event handlers
  private eventHandlers: Map<string, Function[]> = new Map();

  // STUN servers (free public STUN servers)
  private configuration: RTCConfiguration = {
    iceServers: [
      { urls: "stun:stun.l.google.com:19302" },
      { urls: "stun:stun1.l.google.com:19302" },
      { urls: "stun:stun2.l.google.com:19302" },
      { urls: "stun:stun3.l.google.com:19302" },
      { urls: "stun:stun4.l.google.com:19302" },
    ],
    iceCandidatePoolSize: 10,
  };

  constructor() {
    this.setupSignalREventHandlers();
  }

  private setupSignalREventHandlers() {
    // Handle incoming call
    signalRService.subscribe("IncomingAudioCall", async (data) => {
      console.log("📞 Incoming call:", data);
      this.currentCallId = data.callId;
      this.currentCallState = "ringing";
      this.emit("incomingCall", data);
    });

    // Handle call accepted
    signalRService.subscribe("CallAccepted", async (data) => {
      console.log("✅ Call accepted:", data);
      if (data.callData) {
        await this.handleAnswer(data.callData);
      }
      this.currentCallState = "connected";
      this.emit("callAccepted", data);
    });

    // Handle call rejected
    signalRService.subscribe("CallRejected", (data) => {
      console.log("❌ Call rejected:", data);
      this.cleanup();
      this.currentCallState = "ended";
      this.emit("callRejected", data);
    });

    // Handle call ended
    signalRService.subscribe("CallEnded", (data) => {
      console.log("🔚 Call ended:", data);
      this.cleanup();
      this.currentCallState = "ended";
      this.emit("callEnded", data);
    });

    // Handle WebRTC signals
    signalRService.subscribe("CallSignal", async (data) => {
      console.log("📡 Call signal:", data.signalType, data);
      await this.handleSignal(data);
    });

    // Handle start call
    signalRService.subscribe("StartCall", (data) => {
      console.log("🎬 Start call:", data);
      this.emit("startCall", data);
    });

    // Handle errors
    signalRService.subscribe("CallError", (data) => {
      console.error("⚠️ Call error:", data);
      this.emit("callError", data);
    });
  }

  // Initialize local media (microphone)
  async initLocalStream(): Promise<MediaStream> {
    try {
      this.localStream = await navigator.mediaDevices.getUserMedia({
        audio: true,
      });
      return this.localStream;
    } catch (error) {
      console.error("Error accessing microphone:", error);
      throw new Error("Could not access microphone. Please check permissions.");
    }
  }

  // Create peer connection
  private async createPeerConnection(): Promise<RTCPeerConnection> {
    this.peerConnection = new RTCPeerConnection(this.configuration);

    // Add local tracks
    if (this.localStream) {
      this.localStream.getTracks().forEach((track) => {
        if (this.peerConnection && this.localStream) {
          this.peerConnection.addTrack(track, this.localStream);
        }
      });
    }

    // Handle remote stream
    this.peerConnection.ontrack = (event) => {
      console.log("📡 Remote stream received");
      this.remoteStream = event.streams[0];
      this.emit("remoteStream", this.remoteStream);
    };

    // Handle ICE candidates
    this.peerConnection.onicecandidate = (event) => {
      if (event.candidate && this.currentCallId) {
        console.log("🧊 Sending ICE candidate");
        signalRService.sendCallSignal(
          this.currentCallId,
          "ice",
          event.candidate,
        );
      }
    };

    // Monitor connection state
    this.peerConnection.onconnectionstatechange = () => {
      console.log("Connection state:", this.peerConnection?.connectionState);
      if (this.peerConnection?.connectionState === "connected") {
        this.currentCallState = "connected";
        this.emit("connected", null);
      } else if (this.peerConnection?.connectionState === "disconnected") {
        this.emit("disconnected", null);
      } else if (this.peerConnection?.connectionState === "failed") {
        console.error("Connection failed");
        this.emit("connectionFailed", null);
      }
    };

    // Monitor ICE connection state
    this.peerConnection.oniceconnectionstatechange = () => {
      console.log(
        "ICE connection state:",
        this.peerConnection?.iceConnectionState,
      );
    };

    return this.peerConnection;
  }

  // Start a call (caller)
  async startCall(recipientId: number): Promise<void> {
    try {
      this.currentCallState = "calling";
      this.emit("callStateChange", "calling");

      // Initialize local stream
      await this.initLocalStream();

      // Create peer connection
      await this.createPeerConnection();

      // Create offer
      const offer = await this.peerConnection!.createOffer();
      await this.peerConnection!.setLocalDescription(offer);

      this.currentCallId = await signalRService.initiateAudioCall(recipientId);

      // Send offer via SignalR
      if (this.currentCallId) {
        await signalRService.sendCallSignal(this.currentCallId, "offer", offer);
      }
      console.log("📞 Call initiated to user:", recipientId);

    } catch (error) {
      console.error("Error starting call:", error);
      this.cleanup();
      throw error;
    }
  }

  // Accept a call (callee)
  async acceptCall(callId: string): Promise<void> {
    try {
      this.currentCallId = callId;
      this.currentCallState = "calling";

      // Initialize local stream
      await this.initLocalStream();

      // Create peer connection
      await this.createPeerConnection();

      // Send acceptance with empty answer (answer will come after offer)
      await signalRService.acceptCall(callId, "");

      console.log("📞 Call accepted");
    } catch (error) {
      console.error("Error accepting call:", error);
      this.cleanup();
      throw error;
    }
  }

  // Reject a call
  async rejectCall(callId: string): Promise<void> {
    await signalRService.rejectCall(callId);
    this.cleanup();
  }

  // End current call
  async endCall(): Promise<void> {
    if (this.currentCallId) {
      await signalRService.endCall(this.currentCallId);
    }
    this.cleanup();
  }

  // Handle incoming signals (offer, answer, ice)
  private async handleSignal(data: any): Promise<void> {
    const { signalType, signalData, fromUserId } = data;

    try {
      switch (signalType) {
        case "offer":
          await this.handleOffer(signalData, fromUserId);
          break;
        case "answer":
          await this.handleAnswer(signalData);
          break;
        case "ice":
          await this.handleIceCandidate(signalData);
          break;
      }
    } catch (error) {
      console.error("Error handling signal:", error);
    }
  }

  // Handle incoming offer
  private async handleOffer(
    offer: RTCSessionDescriptionInit,
    fromUserId: number,
  ): Promise<void> {
    console.log("📞 Handling offer from user:", fromUserId);

    if (!this.peerConnection) {
      await this.createPeerConnection();
    }

    await this.peerConnection!.setRemoteDescription(
      new RTCSessionDescription(offer),
    );

    // Create answer
    const answer = await this.peerConnection!.createAnswer();
    await this.peerConnection!.setLocalDescription(answer);

    // Send answer back
    await signalRService.sendCallSignal(this.currentCallId!, "answer", answer);
  }

  // Handle incoming answer
  private async handleAnswer(answer: RTCSessionDescriptionInit): Promise<void> {
    console.log("📞 Handling answer");

    if (this.peerConnection && !this.peerConnection.currentRemoteDescription) {
      await this.peerConnection.setRemoteDescription(
        new RTCSessionDescription(answer),
      );
    }
  }

  // Handle ICE candidate
  private async handleIceCandidate(
    candidate: RTCIceCandidateInit,
  ): Promise<void> {
    console.log("🧊 Handling ICE candidate");

    if (this.peerConnection) {
      try {
        await this.peerConnection.addIceCandidate(
          new RTCIceCandidate(candidate),
        );
      } catch (error) {
        console.error("Error adding ICE candidate:", error);
      }
    }
  }

  // Clean up resources
  private cleanup(): void {
    if (this.peerConnection) {
      this.peerConnection.close();
      this.peerConnection = null;
    }

    if (this.localStream) {
      this.localStream.getTracks().forEach((track) => track.stop());
      this.localStream = null;
    }

    this.remoteStream = null;
    this.currentCallId = null;
    this.currentCallState = "idle";
  }

  // Get remote stream for audio element
  getRemoteStream(): MediaStream | null {
    return this.remoteStream;
  }

  getLocalStream(): MediaStream | null {
    return this.localStream;
  }

  getCallState(): CallState {
    return this.currentCallState;
  }

  // Event emitter methods
  on(event: string, handler: Function) {
    if (!this.eventHandlers.has(event)) {
      this.eventHandlers.set(event, []);
    }
    this.eventHandlers.get(event)!.push(handler);
  }

  off(event: string, handler?: Function) {
    if (handler) {
      const handlers = this.eventHandlers.get(event);
      if (handlers) {
        const index = handlers.indexOf(handler);
        if (index > -1) handlers.splice(index, 1);
      }
    } else {
      this.eventHandlers.delete(event);
    }
  }

  private emit(event: string, data: any) {
    const handlers = this.eventHandlers.get(event);
    if (handlers) {
      handlers.forEach((handler) => handler(data));
    }
  }
}

export default new WebRTCService();
