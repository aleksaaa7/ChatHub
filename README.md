# ChatHub

A unified inbox for messaging apps. Messages from Telegram, WhatsApp, Messenger, Instagram and Viber land in one web app, and you can reply from there. Replies go back through the same channel they came from.

I built this as a hometask. Backend is ASP.NET Core Web API on .NET 11, with PostgreSQL (EF Core) for storage and SignalR for real-time updates in the browser.

## What it does

- Shows conversations from all five channels in one list, newest first
- New messages show up live, no page refresh needed
- You can reply from the web UI and the message is sent through the original platform
- Channels can be connected from the UI (the "Kanali" button). Tokens are stored encrypted in the database, so there's no need to touch the backend config
- When you save a Telegram bot token, the app registers the webhook by itself. If the token is wrong, Telegram rejects it and nothing gets saved
- Every webhook endpoint checks that the request really comes from the platform
- The same message is never stored twice (platforms sometimes resend webhooks)

## Channel status

Not everything can be tested end to end without publishing the Meta app or getting a Viber bot approved, so here's where each channel stands:

| Channel | Receiving | Sending | Notes |
|---|---|---|---|
| Telegram | works | works | Bot API |
| Messenger | works | works | Facebook Page. While the Meta app is in dev mode only testers can write to it |
| Instagram | works | works | Professional account, testers only until App Review |
| WhatsApp | simulated | works | Meta doesn't deliver real webhooks to unpublished apps, so I tested receiving with webhook payloads in the same format Meta sends |
| Viber | simulated | needs approved bot | Receiving tested with signed (HMAC-SHA256) callbacks. Viber only allows approved commercial bots to send |

Personal accounts can't be connected through the official APIs, so the app works with business accounts and bots.

## How it's structured

The solution follows Clean Architecture, split into four projects:

```
ChatHub.Domain          entities (Contact, Conversation, Message, ChannelConnection), enums
ChatHub.Application     interfaces, DTOs, MessageService
ChatHub.Infrastructure  EF Core, repository, channel adapters, encrypted settings
ChatHub.Api             controllers, SignalR hub, DI setup, web client (wwwroot)
```

Dependencies only point inwards. Domain doesn't know about the database or HTTP, and Application only defines interfaces that the outer layers implement.

The main idea is that every platform has its own adapter (`IChannelAdapter`) with two methods: `ParseWebhook` turns the platform's JSON into a common `IncomingMessage`, and `SendMessageAsync` calls the platform's API. `MessageService` doesn't know anything about Telegram or Meta. Adding a new channel means writing one adapter and one webhook controller.

A message coming in goes like this:

```
platform → webhook controller (checks the request) → adapter (parses JSON)
         → MessageService (finds or creates contact + conversation, skips duplicates, saves)
         → SignalR → browser
```

And a reply going out:

```
browser → MessagesController → MessageService (picks the adapter by channel)
        → adapter (calls the platform API) → saved only if sending worked → SignalR
```

A few other decisions worth mentioning:

- Adapters read tokens through `IChannelSettings`, which checks the database first and falls back to User Secrets. The adapters don't care where the value comes from, and a new token from the UI works on the next message without a restart.
- `IWebhookRegistrar` is a separate, optional interface. Only Telegram implements it, because Meta webhooks have to be set up in the dashboard.
- `MessageService` notifies the browser through `IRealtimeNotifier`. The SignalR implementation lives in the Api project, so Application has no dependency on it.
- Instagram sends the same webhook format as Messenger, so it reuses the Messenger models.

## Security

- No secrets in the repo, everything local is in User Secrets
- Tokens saved from the UI are encrypted with ASP.NET Core Data Protection. The API never sends them back to the browser
- Webhook checks: Telegram secret header, Meta verify token handshake, Viber HMAC-SHA256 signature (compared with `CryptographicOperations.FixedTimeEquals`)
- The connections API only accepts local requests. Anything coming through the ngrok tunnel has `X-Forwarded-For` and gets a 403
- The web client renders messages with `textContent`, not `innerHTML`

## Running it locally

You'll need the .NET 11 SDK, PostgreSQL and ngrok (the platforms need a public HTTPS URL to send webhooks to).

```bash
git clone https://github.com/aleksaaa7/ChatHub.git
cd ChatHub
```

Set the connection string:

```bash
cd ChatHub.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=chathub;Username=postgres;Password=YOUR_PASSWORD"
cd ..
```

Create the database:

```bash
dotnet ef database update --project ChatHub.Infrastructure --startup-project ChatHub.Api
```

In Visual Studio you can also do this from the Package Manager Console: set the default project to `ChatHub.Infrastructure` and run `Update-Database`.

Run the app:

```bash
dotnet dev-certs https --trust
dotnet run --project ChatHub.Api --launch-profile https
```

It runs on https://localhost:7116. Then start the tunnel:

```bash
ngrok http https://localhost:7116
```

and put the ngrok address in `ChatHub.Api/appsettings.json`:

```json
"App": {
  "PublicBaseUrl": "https://your-subdomain.ngrok-free.dev"
}
```

### Connecting channels

Open the "Kanali" tab in the app. Each channel shows the fields it needs and its webhook URL.

- Telegram: create a bot with @BotFather and paste the token. The webhook is set up automatically.
- WhatsApp, Messenger, Instagram: fill in the tokens and IDs from your Meta app, then put the same webhook URL and verify token in the Meta dashboard and subscribe to `messages`.
- Viber: paste the bot auth token.

You can also configure channels through User Secrets instead. The app uses them when a channel isn't connected from the UI:

```json
{
  "Telegram":  { "BotToken": "...", "WebhookSecret": "..." },
  "WhatsApp":  { "AccessToken": "...", "PhoneNumberId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Messenger": { "PageAccessToken": "...", "PageId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Instagram": { "AccessToken": "...", "AccountId": "...", "VerifyToken": "...", "ApiVersion": "v27.0" },
  "Viber":     { "AuthToken": "...", "BotName": "ChatHub" }
}
```

## API

| Method | Endpoint | |
|---|---|---|
| GET | `/api/conversations` | list of conversations |
| GET | `/api/conversations/{id}/messages` | messages in a conversation |
| POST | `/api/conversations/{id}/messages` | send a reply, body `{ "text": "..." }` |
| GET | `/api/connections` | status of each channel (no tokens) |
| PUT | `/api/connections/{channel}` | save channel settings, empty fields keep the old value |
| DELETE | `/api/connections/{channel}` | remove a channel from the database |
| GET/POST | `/api/webhooks/{channel}` | webhook endpoints for the platforms |
| | `/hubs/inbox` | SignalR hub, sends `MessageReceived` |

## Known limitations

- Meta only allows free replies within 24 hours of the user's last message. After that WhatsApp needs approved templates.
- The Meta app is still in development mode, so only testers can message Messenger and Instagram, and WhatsApp doesn't send real webhooks.
- Viber sending needs an approved bot.
- One connection per channel (one bot, page or number each).
- Only text is handled for now. Voice messages and images are saved with their type, but the files aren't downloaded.
- There's no login. The app is meant to run locally, and the connections API is local-only.
- Data Protection keys are stored per machine, so tokens saved on one computer can't be read on another. You just enter them again, and the app falls back to User Secrets in the meantime.

## What I'd add next

- Meta webhook signature check (`X-Hub-Signature-256`)
- Support for media (voice messages, images)
- More than one bot or page per channel
- Fetching contact names for Messenger and Instagram (right now they show as IDs)
- Login and roles
- Docker Compose and unit tests
