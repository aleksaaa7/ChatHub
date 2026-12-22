using ChatHub.Api.Hubs;
using ChatHub.Api.Realtime;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Services;
using ChatHub.Infrastructure.Channels.Instagram;
using ChatHub.Infrastructure.Channels.Messenger;
using ChatHub.Infrastructure.Channels.Telegram;
using ChatHub.Infrastructure.Channels.Viber;
using ChatHub.Infrastructure.Channels.WhatsApp;
using ChatHub.Infrastructure.Connections;
using ChatHub.Infrastructure.Data;
using ChatHub.Infrastructure.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();



builder.Services.AddOpenApi();
builder.Services.AddDbContext<HubDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddHttpClient<IChannelAdapter, TelegramAdapter>();
builder.Services.AddHttpClient<IChannelAdapter, WhatsAppAdapter>();
builder.Services.AddHttpClient<IChannelAdapter, MessengerAdapter>();
builder.Services.AddHttpClient<IChannelAdapter, InstagramAdapter>();
builder.Services.AddHttpClient<IChannelAdapter, ViberAdapter>();
builder.Services.AddSignalR();
builder.Services.AddScoped<IRealtimeNotifier, SignalRNotifier>();
builder.Services.AddScoped<IChannelSettings, ChannelSettings>();
builder.Services.AddDataProtection()
    .SetApplicationName("ChatHub");

builder.Services.AddScoped<IChannelConnectionStore, ChannelConnectionStore>();
var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapHub<InboxHub>("/hubs/inbox");

app.Run();
