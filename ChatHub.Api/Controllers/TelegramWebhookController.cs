using ChatHub.Application.Interfaces;
using ChatHub.Application.Services;
using ChatHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/webhooks/telegram")]
    public class TelegramWebhookController : ControllerBase
    {
        private readonly IChannelAdapter _adapter;
        private readonly MessageService _messageService;
        private readonly IConfiguration _configuration;

        public TelegramWebhookController(
            IEnumerable<IChannelAdapter> adapters, // mora preko IEnumerable da ne izbaci neki drugi channeltype
            MessageService messageService,
            IConfiguration configuration)
        {
            _adapter = adapters.First(a => a.ChannelType == ChannelType.Telegram);
            _messageService = messageService;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            var expectedSecret = _configuration["Telegram:WebhookSecret"];
            var receivedSecret = Request.Headers["X-Telegram-Bot-Api-Secret-Token"].ToString();

            if (string.IsNullOrEmpty(expectedSecret) || receivedSecret != expectedSecret)
            {
                return Unauthorized();
            }

            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync();

            var messages = _adapter.ParseWebhook(payload);

            foreach (var message in messages)
            {
                await _messageService.ProcessIncomingAsync(message);
            }

            return Ok();
        }
    }
}