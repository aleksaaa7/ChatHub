let currentConversationId = null;

// Nazivi kanala, po redoslijedu ChannelType enuma (stiže kao broj)
const channelNames = ["WhatsApp", "Messenger", "Telegram", "Discord", "Viber", "Instagram"];

// Elementi stranice koje često koristimo
const conversationsList = document.getElementById("conversations");
const messagesBox = document.getElementById("messages");
const chatTitle = document.getElementById("chat-title");
const replyForm = document.getElementById("reply-form");
const replyText = document.getElementById("reply-text");
const replyButton = replyForm.querySelector("button");

// Pretvara datum iz JSON-a u kratko vrijeme, npr. "18:47"
function formatTime(dateString) {
    return new Date(dateString).toLocaleTimeString("sr-RS", { hour: "2-digit", minute: "2-digit" });
}


// ===== Lista razgovora (lijevo) =====

async function loadConversations() {
    const response = await fetch("/api/conversations");
    const conversations = await response.json();

    conversationsList.innerHTML = "";

    for (const conv of conversations) {
        const li = document.createElement("li");
        if (conv.id === currentConversationId) {
            li.classList.add("active");
        }

        // gornji red: oznaka kanala + ime, desno vrijeme
        const top = document.createElement("div");
        top.className = "conv-top";

        const name = document.createElement("span");
        name.className = "conv-name";

        const badge = document.createElement("span");
        badge.className = `badge ch-${conv.channelType}`;
        badge.textContent = channelNames[conv.channelType] ?? "?";

        name.append(badge, conv.contactName);

        const time = document.createElement("span");
        time.className = "conv-time";
        time.textContent = formatTime(conv.lastMessageAt);

        top.append(name, time);

        // donji red: zadnja poruka
        const last = document.createElement("div");
        last.className = "conv-last";
        last.textContent = conv.lastMessageText ?? "(nije tekstualna poruka)";

        li.append(top, last);
        li.addEventListener("click", () => openConversation(conv));

        conversationsList.append(li);
    }
}


// ===== Otvoreni razgovor (desno) =====

async function openConversation(conv) {
    currentConversationId = conv.id;
    chatTitle.textContent = `${conv.contactName} · ${channelNames[conv.channelType] ?? ""}`;

    replyText.disabled = false;
    replyButton.disabled = false;

    const response = await fetch(`/api/conversations/${conv.id}/messages`);
    const messages = await response.json();

    messagesBox.innerHTML = "";
    for (const message of messages) {
        appendMessage(message);
    }

    await loadConversations(); // osvježi listu da se oznaci aktivni razgovor
}

function appendMessage(message) {
    const div = document.createElement("div");
    div.className = message.direction === 1 ? "msg out" : "msg"; // 1 = Outgoing

    const text = document.createElement("div");
    text.textContent = message.text ?? "(nije tekstualna poruka)";

    const time = document.createElement("div");
    time.className = "msg-time";
    time.textContent = formatTime(message.sentAt);

    div.append(text, time);
    messagesBox.append(div);

    messagesBox.scrollTop = messagesBox.scrollHeight; // skroluj na dno
}


// ===== Slanje odgovora =====

replyForm.addEventListener("submit", async (event) => {
    event.preventDefault(); // ne osvježavaj stranicu

    const text = replyText.value.trim();
    if (!text || currentConversationId === null) {
        return;
    }

    replyButton.disabled = true;

    const response = await fetch(`/api/conversations/${currentConversationId}/messages`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ text: text })
    });

    replyButton.disabled = false;

    if (response.ok) {
        replyText.value = "";
        // poruku ne dodajemo ovdje: stici ce preko SignalR-a kao i sve ostale
    } else {
        const error = await response.text();
        alert(`Slanje nije uspjelo: ${error}`);
    }
});


// ===== SignalR: nove poruke u realnom vremenu =====

const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/inbox")
    .withAutomaticReconnect()
    .build();

connection.on("MessageReceived", async (message) => {
    // ako je poruka iz otvorenog razgovora, odmah je prikazi
    if (message.conversationId === currentConversationId) {
        appendMessage(message);
    }

    await loadConversations();
});


async function start() {
    await loadConversations();
    await connection.start();
}

start();