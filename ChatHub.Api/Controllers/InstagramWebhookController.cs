using ChatHub.Application.Interfaces;
using ChatHub.Application.Services;
using ChatHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/webhooks/instagram")]
    public class InstagramWebhookController : ControllerBase
    {
        private readonly IChannelAdapter _adapter;
        private readonly MessageService _messageService;
        private readonly IConfiguration _configuration;

        public InstagramWebhookController(
            IEnumerable<IChannelAdapter> adapters,
            MessageService messageService,
            IConfiguration configuration)
        {
            _adapter = adapters.First(a => a.ChannelType == ChannelType.Instagram);
            _messageService = messageService;
            _configuration = configuration;
        }


        [HttpGet]
        public IActionResult Verify(
            [FromQuery(Name = "hub.mode")] string? mode,
            [FromQuery(Name = "hub.verify_token")] string? verifyToken,
            [FromQuery(Name = "hub.challenge")] string? challenge)
        {
            var expectedToken = _configuration["Instagram:VerifyToken"];

            if (mode == "subscribe"
                && !string.IsNullOrEmpty(expectedToken)
                && verifyToken == expectedToken)
            {
                return Content(challenge ?? string.Empty, "text/plain");
            }

            return Forbid();
        }

        [HttpPost]
        public async Task<IActionResult> Receive() // prave poruke
        {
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