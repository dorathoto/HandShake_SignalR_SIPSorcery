# WebRTC Handshake PoC com SignalR

Esta é uma Prova de Conceito (PoC) que demonstra o handshake inicial do WebRTC usando SignalR como servidor de sinalização. O projeto consiste em dois componentes principais:

1. **SignalRServer** - Aplicação ASP.NET Core MVC que serve como servidor de sinalização e interface web
2. **ConsoleClient** - Aplicação Console .NET que representa os peers remotos

## Estrutura do Projeto

```
WebRTCSignalingSolution/
├── SignalRServer/                 # Servidor web ASP.NET Core MVC
│   ├── Hubs/
│   │   └── SignalingHub.cs       # Hub SignalR para orquestração
│   ├── Views/Home/
│   │   └── Index.cshtml          # Interface web
│   ├── wwwroot/js/
│   │   └── main.js               # Lógica WebRTC do browser
│   └── Program.cs                # Configuração do servidor
├── ConsoleClient/                 # Cliente console
│   ├── Program.cs                # Lógica WebRTC com SIPSorcery
│   ├── appsettings.json          # Config para Console 1
│   └── appsettings.console2.json # Config para Console 2
└── README.md
```

## Como Executar

### 1. Pré-requisitos
- .NET 8.0 SDK instalado
- Certificado de desenvolvimento HTTPS configurado

### 2. Executar o Servidor SignalR
```bash
cd SignalRServer
dotnet run
```
O servidor será iniciado em `https://localhost:7029` (ou porta similar).

### 3. Executar os Clientes Console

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

### 4. Testar o Handshake
1. Abra o navegador em `https://localhost:7029`
2. Selecione um dos consoles no dropdown (Console 1 ou Console 2)
3. Clique em "Iniciar Handshake"
4. Observe os logs no navegador e no terminal do console correspondente

## Fluxo de Sinalização

1. **Inicialização**: Cada ConsoleClient se registra no Hub com seu GUID único
2. **Offer**: O browser cria uma RTCPeerConnection, gera uma offer e a envia via SignalR
3. **Relay**: O Hub retransmite a offer para o console específico
4. **Answer**: O console cria sua RTCPeerConnection, processa a offer e envia uma answer
5. **ICE Candidates**: Ambos os lados trocam candidatos ICE através do Hub
6. **Conexão**: O estado da conexão progride até "connected"

## Logs Esperados

### No Browser:
```
[14:30:15] Conectado ao SignalR Hub.
[14:30:20] Iniciando handshake com 11111111-1111-1111-1111-111111111111
[14:30:20] Offer criada e definida como localDescription.
[14:30:20] Enviando Offer para o Hub...
[14:30:21] Answer recebida do Hub.
[14:30:21] Answer definida como remoteDescription.
[14:30:21] Enviando ICE Candidate...
[14:30:22] Recebendo ICE Candidate...
[14:30:23] Estado da conexão WebRTC alterado para: connected
[14:30:23] LOG DE SUCESSO FINAL: Conexão estabelecida!
```

### No Console:
```
[14:30:15] Conectado ao SignalR Hub.
[14:30:15] Registrado com ID: 11111111-1111-1111-1111-111111111111
[14:30:20] Offer recebida.
[14:30:20] Offer definida como remoteDescription.
[14:30:21] Answer criada e definida como localDescription.
[14:30:21] Enviando Answer para o Hub...
[14:30:21] Enviando ICE Candidate...
[14:30:22] Recebendo ICE Candidate...
[14:30:23] Estado da conexão WebRTC alterado para: connected
[14:30:23] LOG DE SUCESSO FINAL: Conexão estabelecida!
```

## Configuração de Porta

Se o servidor SignalR executar em uma porta diferente de 7029, ajuste a constante `hubUrl` no arquivo `ConsoleClient/Program.cs`:

```csharp
const string hubUrl = "https://localhost:SUA_PORTA/signalingHub";
```

## Tecnologias Utilizadas

- **ASP.NET Core 8.0** - Framework web
- **SignalR** - Comunicação em tempo real
- **SIPSorcery** - Biblioteca WebRTC para .NET
- **JavaScript WebRTC API** - WebRTC no browser

## Limitações da PoC

Esta implementação foca **exclusivamente no handshake WebRTC**:
- ✅ Estabelecimento de conexão peer-to-peer
- ✅ Troca de SDP (offer/answer)
- ✅ Troca de ICE candidates
- ❌ Não há captura de mídia (áudio/vídeo)
- ❌ Não há canais de dados
- ❌ Tratamento de erros básico

O objetivo é validar que a sinalização funciona corretamente e que a conexão WebRTC pode ser estabelecida entre o browser e a aplicação console .NET.
