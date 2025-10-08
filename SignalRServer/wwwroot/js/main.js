"use strict";

const logArea = document.getElementById('log');
const startButton = document.getElementById('startButton');
const consoleSelect = document.getElementById('console-select');

function log(message) {
    console.log(message);
    logArea.textContent += `[${new Date().toLocaleTimeString()}] ${message}\n`;
    logArea.scrollTop = logArea.scrollHeight;
}

// 1. Conexão com o SignalR Hub
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/signalingHub")
    .configureLogging(signalR.LogLevel.Information)
    .build();

let peerConnection;
let selectedConsoleId;
let iceCandidateQueue = []; // A fila deve ser declarada aqui no escopo global.

// Configuração do RTCPeerConnection (usando um servidor STUN público do Google)
const configuration = {
    iceServers: [{ urls: 'stun:stun.l.google.com:19302' }]
};

// 2. Lógica de Handshake
async function startHandshake() {
    log("-----------------------------------------");

    // ✅ Garante que qualquer conexão anterior seja encerrada.
    if (peerConnection) {
        log("Fechando conexão anterior...");
        peerConnection.close();
        peerConnection = null;
    }

    selectedConsoleId = consoleSelect.value;
    log(`Iniciando handshake com ${selectedConsoleId}`);
    startButton.disabled = true;

    // Limpa a fila para uma nova conexão
    iceCandidateQueue = [];

    peerConnection = new RTCPeerConnection(configuration);

    // Evento: ICE Candidate encontrado
    peerConnection.onicecandidate = event => {
        if (event.candidate) {
            log("Enviando ICE Candidate para o console...");
            connection.invoke("SendIceCandidateToConsole", selectedConsoleId, JSON.stringify(event.candidate));
        }
    };

    // Evento: Estado da conexão muda
    peerConnection.onconnectionstatechange = () => {
        if (!peerConnection) return; // Ignora eventos de conexões já fechadas
        log(`Estado da conexão WebRTC alterado para: ${peerConnection.connectionState}`);
        if (peerConnection.connectionState === 'connected') {
            log("LOG DE SUCESSO FINAL: Conexão estabelecida!");
        }
        if (peerConnection.connectionState === 'failed' || peerConnection.connectionState === 'disconnected' || peerConnection.connectionState === 'closed') {
            startButton.disabled = false;
        }
    };

    try {
        // Criar Offer
        const offer = await peerConnection.createOffer();
        await peerConnection.setLocalDescription(offer);
        log("Offer criada e definida como localDescription.");

        // Enviar Offer para o Console via SignalR
        log("Enviando Offer para o Hub...");
        await connection.invoke("SendOffer", selectedConsoleId, JSON.stringify(offer));
    } catch (error) {
        log(`Erro ao criar/enviar offer: ${error.message}`);
        startButton.disabled = false;
    }
}

// 3. Recebendo mensagens do Hub
// Recebe a Answer do ConsoleClient
connection.on("ReceiveAnswer", async (answerSdp) => {
    try {
        log("Answer recebida do Hub.");
        const answer = JSON.parse(answerSdp);
        //https://developer.mozilla.org/en-US/docs/Web/API/RTCPeerConnection/setRemoteDescription
        // Verifica se a descrição remota ainda não foi definida
        if (peerConnection && !peerConnection.remoteDescription) {
            await peerConnection.setRemoteDescription(answer);
            log("Answer definida como remoteDescription.");

            // ✅ PASSO 3: Processar a fila de candidatos
            log(`Processando ${iceCandidateQueue.length} candidatos da fila...`);
            iceCandidateQueue.forEach(candidate => {
                log("Processando candidato da fila. Conteúdo:");
                console.log(candidate); // Log detalhado do objeto
                peerConnection.addIceCandidate(candidate).catch(e => log(`Erro ao adicionar candidato da fila: ${e}`));
            });
            // Limpar a fila após o processamento
            iceCandidateQueue = [];
        }
    } catch (error) {
        log(`Erro ao processar answer: ${error.message}`);
        startButton.disabled = false;
    }
});

// Recebe um ICE Candidate do ConsoleClient
connection.on("ReceiveIceCandidate", async (candidateStr) => {
    try {
        const candidate = JSON.parse(candidateStr);
        // ✅ Log detalhado para depuração
        log("Recebendo ICE Candidate do console. Conteúdo:");
        console.log(candidate);

        if (peerConnection && peerConnection.remoteDescription) {
            log("Adicionando candidato diretamente.");
            await peerConnection.addIceCandidate(candidate);
        } else {
            log("RemoteDescription nula. Adicionando candidato à fila.");
            iceCandidateQueue.push(candidate);
        }
    } catch (error) {
        log(`Erro ao processar ICE candidate recebido: ${error.message}`);
    }
});

// Iniciar a conexão com o Hub
async function initialize() {
    try {
        await connection.start();
        log("Conectado ao SignalR Hub.");
        startButton.disabled = false;
    } catch (err) {
        log(`Erro ao conectar ao SignalR: ${err}`);
        startButton.disabled = true;
        // Tentar reconectar após 5 segundos
        setTimeout(initialize, 5000);
    }
}

// Event listeners
startButton.addEventListener('click', startHandshake);

// Reconexão automática
connection.onclose(async () => {
    log("Conexão SignalR perdida. Tentando reconectar...");
    startButton.disabled = true;
    await initialize();
});

// Inicializar quando a página carregar
initialize();

