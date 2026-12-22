let currentConversationId = null;

const channelNames = ["WhatsApp", "Messenger", "Telegram", "Discord", "Viber", "Instagram"];

const conversationsList = document.getElementById("conversations");
const messagesBox = document.getElementById("messages");
const chatTitle = document.getElementById("chat-title");
const replyForm = document.getElementById("reply-form");
const replyText = document.getElementById("reply-text");
const replyButton = replyForm.querySelector("button");


function formatTime(dateString) {
    return new Date(dateString).toLocaleTimeString("sr-RS", { hour: "2-digit", minute: "2-digit" });
}


async function loadConversations() {
    const response = await fetch("/api/conversations");
    if (!response.ok) {
        console.error("Ne mogu ucitati razgovore:", response.status);
        return;
    }

    const conversations = await response.json();

    conversationsList.innerHTML = "";

    for (const conv of conversations) {
        const li = document.createElement("li");
        if (conv.id === currentConversationId) {
            li.classList.add("active");
        }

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

        const last = document.createElement("div");
        last.className = "conv-last";
        last.textContent = conv.lastMessageText ?? "(nije tekstualna poruka)";

        li.append(top, last);
        li.addEventListener("click", () => openConversation(conv));

        conversationsList.append(li);
    }
}


async function openConversation(conv) {
    currentConversationId = conv.id;
    chatTitle.textContent = `${conv.contactName} · ${channelNames[conv.channelType] ?? ""}`;

    replyText.disabled = false;
    replyButton.disabled = false;

    await loadMessages();
    await loadConversations(); // refreshh listu da se označi aktivni razgovor
}

async function loadMessages() {
    if (currentConversationId === null) {
        return;
    }

    const response = await fetch(`/api/conversations/${currentConversationId}/messages`);
    if (!response.ok) {
        console.error("Ne mogu učitati poruke:", response.status);
        return;
    }

    const messages = await response.json();

    messagesBox.innerHTML = "";
    for (const message of messages) {
        appendMessage(message);
    }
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


replyForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    const text = replyText.value.trim();
    if (!text || currentConversationId === null) {
        return;
    }

    replyButton.disabled = true;

    try {
        const response = await fetch(`/api/conversations/${currentConversationId}/messages`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ text: text })
        });

        if (response.ok) {
            replyText.value = "";
           
        } else {
            const error = await response.text();
            alert(`Slanje nije uspjelo: ${error}`);
        }
    } catch {
        alert("Server nije dostupan. Provjeri da li aplikacija radi.");
    } finally {
        replyButton.disabled = false;
    }
});


const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/inbox")
    .withAutomaticReconnect()
    .build();

connection.on("MessageReceived", async (message) => {
    if (message.conversationId === currentConversationId) {
        appendMessage(message);
    }

    await loadConversations();
});

connection.onreconnecting(() => {
    console.warn("SignalR: veza prekinuta, pokušavam ponovo...");
});

connection.onreconnected(async () => {
    console.info("SignalR: ponovo spojeno.");
    await loadConversations();
    await loadMessages();
});

connection.onclose(() => {
    console.warn("SignalR: veza zatvorena, novi pokušaj za 5 s.");
    setTimeout(startConnection, 5000);
});

async function startConnection() {
    try {
        await connection.start();
        console.info("SignalR: spojeno.");
        await loadConversations();
        await loadMessages();
    } catch (err) {
        console.warn("SignalR: spajanje nije uspjelo, novi pokušaj za 5 s.", err);
        setTimeout(startConnection, 5000);
    }
}

startConnection();