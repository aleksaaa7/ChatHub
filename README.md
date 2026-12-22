# ChatHub

**ChatHub** is a unified inbox: messages from several messaging platforms arrive in one place, and you can reply to them from a single web interface, in real time.

Built with **.NET 11 (ASP.NET Core Web API)**, **PostgreSQL**, **EF Core** and **SignalR**, following **Clean Architecture**.

---

## Features

- One inbox for **Telegram, WhatsApp, Messenger, Instagram and Viber**
- **Real-time** updates (SignalR): new messages appear instantly, without refreshing
- **Reply** to any conversation from the web UI; the message goes out through the original channel
- **Connect channels from the UI** (⚙ Kanali): tokens are entered in the browser and stored **encrypted** in the database, with no backend changes or restarts
- **Automatic Telegram webhook registration** when a bot token is saved (the token is validated before it is stored)
- **Webhook verification** for every channel (secret token, verify token, HMAC signature)
- **Duplicate protection**: the same incoming message is never stored twice

## Channel status

| Channel | Receive | Send | Notes |
|---|---|---|---|
| Telegram | ✅ | ✅ | Bot API, works for any user who writes to the bot |
| Messenger | ✅ | ✅ | Facebook Page; while the Meta app is in development mode, only app roles/testers can write |
| Instagram | ✅ | ✅ | Instagram professional account; testers only until App Review |
| WhatsApp | ⚠️ | ✅ | Cloud API. Real incoming webhooks are delivered only after the Meta app is published; receiving was verified with simulated webhook payloads |
| Viber | ✅ | ⏳ | Receiving verified with signed (HMAC-SHA256) simulated callbacks; sending requires an approved Viber bot |

> Personal accounts cannot be connected through official APIs, so ChatHub works with **business accounts and bots**, which is how such tools work in practice.

---

## Architecture

```
ChatHub.Domain          Entities (Contact, Conversation, Message, ChannelConnection), enums
       ▲
ChatHub.Application     Interfaces (IChannelAdapter, IMessageRepository, IChannelSettings, ...),
       ▲                DTOs, MessageService (business logic)
       │
ChatHub.Infrastructure  EF Core (HubDbContext, migrations), repositories,
       ▲                channel adapters (Telegram, WhatsApp, Messenger, Instagram, Viber),
       │                encrypted channel settings
       │
ChatHub.Api             Controllers (webhooks, conversations, messages, connections),
                        SignalR hub, DI setup, static web client (wwwroot)
```

Dependencies point **inwards**: Domain knows nothing about the other layers, and Application only defines interfaces that Infrastructure implements.

### Incoming message flow

```
Platform ──webhook──► WebhookController ──► IChannelAdapter.ParseWebhook()
                                               │  (platform JSON → IncomingMessage)
                                               ▼
                                         MessageService.ProcessIncomingAsync()
                                               │  find/create Contact + Conversation,
                                               │  skip duplicates, save Message
                                               ▼
                                         PostgreSQL ──► SignalR ──► Web UI
```

### Outgoing message flow

```
Web UI ──POST──► MessagesController ──► MessageService.SendReplyAsync()
                                           │  pick adapter by channel type
                                           ▼
                                     IChannelAdapter.SendMessageAsync() ──► Platform API
                                           │
                                           ▼
                                     save outgoing Message ──► SignalR ──► Web UI
```

### Key design decisions

- **Adapter pattern:** every platform implements `IChannelAdapter` (`ParseWebhook` + `SendMessageAsync`). Adding a new channel means adding one adapter and one webhook controller; `MessageService` does not change.
- **Repository pattern:** `MessageService` depends on `IMessageRepository`, not on EF Core.
- **`IChannelSettings` with fallback:** adapters read their settings from the database (entered through the UI); if a channel is not connected there, they fall back to configuration (User Secrets). Adapters do not know where the values come from.
- **`IWebhookRegistrar` (optional interface):** only adapters that can register their own webhook (Telegram) implement it; the controller checks `adapter is IWebhookRegistrar`.
- **`IRealtimeNotifier`:** the Application layer notifies clients through an interface; the SignalR implementation lives in the Api layer.
- **Shared Meta logic:** Messenger and Instagram use the same webhook format, so Instagram reuses the Messenger models.

---

## Security

- **No secrets in the repository:** local configuration uses .NET **User Secrets**.
- **Channel tokens entered in the UI are encrypted** with ASP.NET Core **Data Protection** before they are written to the database. The API never returns tokens to the browser.
- **Webhook verification:**
  - Telegram: `X-Telegram-Bot-Api-Secret-Token` header
  - Meta (WhatsApp, Messenger, Instagram): `hub.verify_token` handshake
  - Viber: `X-Viber-Content-Signature` HMAC-SHA256, compared in constant time (`CryptographicOperations.FixedTimeEquals`)
- **Connections API is local-only:** requests that come through the public tunnel (they carry `X-Forwarded-For`) get `403`, so nobody outside can change the tokens.
- **XSS protection:** the web client renders all message content with `textContent`, never `innerHTML`.

---

## Tech stack

| | |
|---|---|
| Backend | .NET 11, ASP.NET Core Web API |
| Database | PostgreSQL, Entity Framework Core (Npgsql) |
| Real-time | SignalR |
| Encryption | ASP.NET Core Data Protection |
| Frontend | HTML, CSS, vanilla JavaScript (served from `wwwroot`) |
| Tunnel (dev) | ngrok |

---

## Getting started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/)
- [ngrok](https://ngrok.com/) (the platforms need a public HTTPS URL to deliver webhooks)

### 1. Clone

```bash
git clone https://github.com/aleksaaa7/ChatHub.git
cd ChatHub
```

### 2. Database connection (User Secrets)

```bash
cd ChatHub.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=chathub;Username=postgres;Password=YOUR_PASSWORD"
```

### 3. Create the database

```bash
dotnet ef database update --project ChatHub.Infrastructure --startup-project ChatHub.Api
```

(Visual Studio: Package Manager Console, Default project `ChatHub.Infrastructure`, then `Update-Database`.)

### 4. Run

```bash
dotnet dev-certs https --trust
dotnet run --project ChatHub.Api --launch-profile https
```

Open **https://localhost:7116**.

### 5. Public URL for webhooks

```bash
ngrok http https://localhost:7116
```

Put the ngrok address in `ChatHub.Api/appsettings.json`:

```json
"App": {
  "PublicBaseUrl": "https://your-subdomain.ngrok-free.dev"
}
```

### 6. Connect channels

Click **⚙ Kanali** in the web UI. Each channel shows its webhook URL (with a copy button) and the fields it needs.

- **Telegram:** create a bot with [@BotFather](https://t.me/BotFather) and paste the bot token. The webhook secret is generated and the webhook is registered automatically.
- **WhatsApp / Messenger / Instagram:** enter the tokens and IDs from your Meta app, then set the same webhook URL and verify token in the Meta App Dashboard and subscribe to the `messages` field.
- **Viber:** enter the bot auth token.

Alternatively, channels can be configured with User Secrets (used as a fallback):

```json
{
  "Telegram":  { "BotToken": "...", "WebhookSecret": "..." },
  "WhatsApp":  { "AccessToken": "...", "PhoneNumberId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Messenger": { "PageAccessToken": "...", "PageId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Instagram": { "AccessToken": "...", "AccountId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Viber":     { "AuthToken": "...", "BotName": "ChatHub" }
}
```

---

## API

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/conversations` | All conversations, newest first |
| GET | `/api/conversations/{id}/messages` | Messages of one conversation |
| POST | `/api/conversations/{id}/messages` | Send a reply `{ "text": "..." }` |
| GET | `/api/connections` | Status of every channel (never returns tokens) |
| PUT | `/api/connections/{channel}` | Save channel settings (empty fields keep existing values) |
| DELETE | `/api/connections/{channel}` | Remove a channel from the database (falls back to configuration) |
| GET/POST | `/api/webhooks/{telegram,whatsapp,messenger,instagram,viber}` | Webhook endpoints called by the platforms |
| WS | `/hubs/inbox` | SignalR hub, event `MessageReceived` |

---

## Known limitations

- **Meta messaging windows:** WhatsApp, Messenger and Instagram only allow free-form replies within 24 hours of the user's last message (WhatsApp needs approved templates outside that window).
- **Meta app in development mode:** only people with a role on the app (admins, testers) can message Messenger/Instagram, and WhatsApp does not deliver real incoming webhooks. Publishing the app and passing App Review removes this.
- **Viber:** sending requires an approved bot.
- **One connection per channel:** one bot/page/number per platform.
- **Text messages:** media messages are recorded with their type, but files are not downloaded or displayed yet.
- **No user authentication:** the inbox is meant to run locally; the Connections API is restricted to local requests.
- **Data Protection keys are per machine:** tokens saved on one computer cannot be decrypted on another; they need to be entered again (the app falls back to configuration meanwhile).

## Possible improvements

- Meta webhook signature validation (`X-Hub-Signature-256`)
- Multiple connections per channel (several bots, pages or numbers)
- Media support (download voice messages and images)
- User authentication and roles
- Docker Compose (API + PostgreSQL)
- Automated tests (unit tests for adapters and `MessageService`)
- More channels (e.g. Discord)
