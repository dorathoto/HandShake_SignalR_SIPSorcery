# WebRTC Handshake PoC com SignalR

This is a Proof of Concept (PoC) demonstrating the initial WebRTC handshake using SignalR as the signaling server. The project consists of two main components:



1. **SignalRServer** - ASP.NET Core MVC application that serves as a signaling server and web interface
2. **ConsoleClient** - .NET console application that represents remote peers

## Estrutura do Projeto

```
WebRTCSignalingSolution/
├── SignalRServer/ 				# ASP.NET Core MVC web server
│ 	├── Hubs/
│ 	│ └── SignalingHub.cs 		# SignalR hub for orchestration
│ 	├── Views/Home/
│ 	│ └── Index.cshtml 			# Web interface
│ 	├── wwwroot/js/
│ 	│ └── main.js 				# Browser WebRTC logic
│ 	└── Program.cs 				# Server configuration
├── ConsoleClient/ 				# Console client
│ 	├── Program.cs 				# Logic WebRTC with SIPSorcery
│ 	├── appsettings.json 			# Config for Console 1
│ 	└── appsettings.console2.json # Config for Console 2
└── README.md
```

## How to Run

### 1. Prerequisites
- .NET 8.0 SDK 


### 2. Executar o Servidor SignalR
```bash
cd SignalRServer
dotnet run
```
The server will be started on `https://localhost:7273` (or similar port).

### 3. Run the Console Clients

**Console 1:**
```bash
cd ConsoleClient
dotnet run
```

**Console 2 (em outro terminal):**
```bash
cd ConsoleClient
cp appsettings.console2.json appsettings.json
dotnet run
```

### 4. Test the Handshake
1. Open your browser at `https://localhost:7273`
2. Select one of the consoles from the dropdown (Console 1 or Console 2)
3. Click "Start Handshake"
4. Observe the logs in the browser and in the corresponding console terminal

## Signaling Flow

1. **Initialization**: Each ConsoleClient registers with the Hub with its unique GUID
2. **Offer**: The browser creates an RTCPeerConnection, generates an offer, and sends it via SignalR
3. **Relay**: The Hub relays the offer to the specified console
4. **Answer**: The console creates its RTCPeerConnection, processes the offer, and sends an answer
5. **ICE Candidates**: Both sides exchange ICE candidates through the Hub
6. **Connection**: The connection state progresses to "connected"

## Expected Logs

### In Browser:
```
[14:30:15] Connected to SignalR Hub.
[14:30:20] Initiating handshake with 11111111-1111-1111-1111-11111111111
[14:30:20] Offer created and set as localDescription.
[14:30:20] Sending Offer to Hub...
[14:30:21] Response received from Hub.
[14:30:21] Response set as remoteDescription. [14:30:21] Sending ICE Candidate...
[14:30:22] Receiving ICE Candidate...
[14:30:23] WebRTC connection state changed to: connected
[14:30:23] FINAL SUCCESS LOG: Connection established!
```

### In Console:
```
[14:30:15] Connected to SignalR Hub.
[14:30:15] Registered with ID: 11111111-1111-1111-1111-11111111111
[14:30:20] Offer received.
[14:30:20] Offer set as remoteDescription.
[14:30:21] Answer created and set as localDescription.
[14:30:21] Sending Response to Hub...
[14:30:21] Sending ICE Candidate...
[14:30:22] Receiving ICE Candidate...
[14:30:23] WebRTC connection status changed to: connected
[14:30:23] FINAL SUCCESS LOG: Connection established!
```



```csharp
const string hubUrl = "https://localhost:SUA_PORTA/signalingHub";
```

# Known BUGS

- **peerConnection.addIceCandidate(candidate)** -  OperationError: Failed to execute 'addIceCandidate' on 'RTCPeerConnection': Error processing ICE candidate

I thought it could be a RACE condition problem, but it wasn't.


It could be a serialization problem, but apparently not. My candidate serialized by Javascript:
```
{ 
"candidate": "candidate:42032162 1 udp 2113940223 2804:7f0:9101:239d:895f:27e1:f0b9:da9a 64082 typ host generation 0", 
"sdpMid": "0", 
"sdpMLineIndex": 0, 
"usernameFragment": "PXDL"
}
```
example from https://webrtc.github.io/samples/src/content/peerconnection/pc1/:
```
{ 
"candidate": "candidate:437944273 1 udp 2122129151 172.27.80.1 53470 typ host generation 0 ufrag KeeV network-id 1", 
"sdpMid": "0", 
"sdpMLineIndex": 0, 
"usernameFragment": "KeeV"
}
```

Would there be a conflict between addIceCandidate Javascript and SIPSorcery?