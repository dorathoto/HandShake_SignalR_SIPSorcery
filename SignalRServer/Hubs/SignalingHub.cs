using Microsoft.AspNetCore.SignalR;

public class SignalingHub : Hub
{
    // O ConsoleClient se identifica com este método
    public async Task Register(string consoleId)
    {
        // Associa o ConnectionId atual do SignalR com o GUID do console
        await Groups.AddToGroupAsync(Context.ConnectionId, consoleId);
        // Log no servidor para depuração
        Console.WriteLine($"--> Console registrado: {consoleId} com ConnectionId: {Context.ConnectionId}");
    }

    // O Browser envia a oferta para um ConsoleClient específico
    public async Task SendOffer(string consoleId, string offerSdp)
    {
        Console.WriteLine($"--> Offer recebida do browser para o console: {consoleId}");
        // Retransmite a oferta para o grupo do console (que contém apenas 1 membro)
        // Também envia o ConnectionId do browser para que o console saiba para quem responder
        await Clients.Group(consoleId).SendAsync("ReceiveOffer", offerSdp, Context.ConnectionId);
    }

    // O ConsoleClient envia a resposta de volta para o Browser que iniciou
    public async Task SendAnswer(string browserConnectionId, string answerSdp)
    {
        Console.WriteLine($"--> Answer recebida do console para o browser: {browserConnectionId}");
        // Envia a resposta diretamente para o ConnectionId do browser
        await Clients.Client(browserConnectionId).SendAsync("ReceiveAnswer", answerSdp);
    }

    // O Browser envia um candidato ICE para o ConsoleClient
    public async Task SendIceCandidateToConsole(string consoleId, string candidate)
    {
        // Retransmite o candidato para o console
        await Clients.Group(consoleId).SendAsync("ReceiveIceCandidate", candidate);
    }

    // O ConsoleClient envia um candidato ICE para o Browser
    public async Task SendIceCandidateToBrowser(string browserConnectionId, string candidate)
    {
        // Retransmite o candidato para o browser
        await Clients.Client(browserConnectionId).SendAsync("ReceiveIceCandidate", candidate);
    }
}
