using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SIPSorcery.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

// --- Configuração Inicial ---
var builder = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false);

IConfiguration config = builder.Build();
string? myId = config["Id"];

if (string.IsNullOrEmpty(myId) || !Guid.TryParse(myId, out _))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("Erro: 'Id' inválido ou não encontrado no appsettings.json.");
    Console.ResetColor();
    return;
}

// URL do servidor SignalR (ajuste se necessário, especialmente a porta)
const string hubUrl = "https://localhost:7273/signalingHub"; // <-- ATENÇÃO: Verifique a porta do seu projeto SignalRServer!

Console.WriteLine($"Iniciando ConsoleClient com ID: {myId}");

// --- Conexão com SignalR ---
var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options =>
    {
        // Ignora a validação do certificado SSL para desenvolvimento local
        options.HttpMessageHandlerFactory = (handler) =>
        {
            if (handler is HttpClientHandler clientHandler)
            {
                clientHandler.ServerCertificateCustomValidationCallback =
                    (sender, certificate, chain, sslPolicyErrors) => true;
            }
            return handler;
        };
    })
     .AddJsonProtocol(options =>
     {
         options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
     })
    .Build();

RTCPeerConnection? peerConnection = null;

// --- Lógica de Sinalização WebRTC ---

// Recebe a Offer do Browser
connection.On<string, string>("ReceiveOffer", async (offerSdp, browserConnectionId) =>
{
    Log("Offer recebida.");

    var rtcConfig = new RTCConfiguration { iceServers = new List<RTCIceServer> { new RTCIceServer { urls = "stun:stun.l.google.com:19302" } } };
    peerConnection = new RTCPeerConnection(rtcConfig);

    // Evento: ICE Candidate encontrado

    // o correto seria recebe o candidate e serializa pelo proprio comando do syspsorcery toJSON() mas falha no client js.
    // peerConnection.onicecandidate += (candidate) =>
    //{
    //    if (candidate != null)
    //    {
    //        Log("Enviando ICE Candidate...", ConsoleColor.Green);
    //        connection.SendAsync("SendIceCandidateToBrowser", browserConnectionId, candidate.toJSON());
    //    }
    //};


    //v2
    peerConnection.onicecandidate += (candidate) =>
    {
        if (candidate != null)
        {
            Log("Enviando ICE Candidate...", ConsoleColor.Green);
            var rtcCandInit = new RTCIceCandidateInit
            {
                sdpMid = candidate.sdpMid ?? candidate.sdpMLineIndex.ToString(),
                sdpMLineIndex = candidate.sdpMLineIndex,
                usernameFragment = candidate.usernameFragment,
                candidate = "candidate:" + candidate.ToString()
            };
            //string jsonString = JsonSerializer.Serialize(candidate);
            string jsonString = JsonSerializer.Serialize(rtcCandInit);


            //   Agora, enviar este DTO simples. O SignalR não terá problemas em serializá - lo em js limpo
            connection.SendAsync("SendIceCandidateToBrowser", browserConnectionId, jsonString);
        }
    };




    // Evento: Estado da conexão muda
    peerConnection.onconnectionstatechange += (state) =>
    {
        Log($"Estado da conexão WebRTC alterado para: {state}");
        if (state == RTCPeerConnectionState.connected)
        {
            Log("LOG DE SUCESSO FINAL: Conexão estabelecida!");
        }
    };

    try
    {

        //recebeu um offer do browser (JSON)

        //obs o type vem como "offer" em string e a classe espera um enum
        var options = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter() },// Adiciona o conversor que permite ler/escrever enums como strings
            PropertyNameCaseInsensitive = true // Boa prática: permite que o JSON tenha "Type" ou "type" e funcione
        };


        var offer = JsonSerializer.Deserialize<RTCSessionDescriptionInit>(offerSdp, options);
        peerConnection.setRemoteDescription(offer);
        Log("Offer definida como remoteDescription.");

        // Cria a Answer
        var answer = peerConnection.createAnswer();
        await peerConnection.setLocalDescription(answer);
        Log("Answer criada e definida como localDescription.");

        // Envia a Answer de volta para o Browser
        Log("Enviando Answer para o Hub...");


        //  Reutilizando as 'options' para serializar o enum como string ("answer")
        await connection.SendAsync("SendAnswer", browserConnectionId, JsonSerializer.Serialize(answer, options));
    }
    catch (Exception ex)
    {
        Log($"Erro ao processar offer: {ex.Message}", ConsoleColor.Red);
    }
});

// Recebe um ICE Candidate do Browser
connection.On<string>("ReceiveIceCandidate", (candidate) =>
{
    try
    {
        Log("Recebendo ICE Candidate...", ConsoleColor.Green);
        var candidateInit = JsonSerializer.Deserialize<RTCIceCandidateInit>(candidate);
        peerConnection?.addIceCandidate(candidateInit);
    }
    catch (Exception ex)
    {
        Log($"Erro ao processar ICE candidate: {ex.Message}", ConsoleColor.Red);
    }
});

// --- Inicialização ---
try
{
    await connection.StartAsync();
    Log("Conectado ao SignalR Hub.");

    // Registra este console no Hub com seu ID
    await connection.SendAsync("Register", myId);
    Log($"Registrado com ID: {myId}");
}
catch (Exception ex)
{
    Log($"Erro ao conectar ou registrar: {ex.Message}", ConsoleColor.Red);
    return;
}

Console.WriteLine("\nAguardando handshake... Pressione qualquer tecla para sair.");
Console.ReadKey();

// Cleanup
try
{
    peerConnection?.close();
    await connection.DisposeAsync();
}
catch (Exception ex)
{
    Log($"Erro durante cleanup: {ex.Message}", ConsoleColor.Yellow);
}

// --- Funções Auxiliares ---
void Log(string message, ConsoleColor color = ConsoleColor.White)
{
    Console.ForegroundColor = color;
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
    Console.ResetColor();
}
