using System.Security.Cryptography;
using System.Text;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Services;
using ChatHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/webhooks/viber")]
    public class ViberWebhookController : ControllerBase
    {
        private readonly IChannelAdapter _adapter;
        private readonly MessageService _messageService;
        private readonly IConfiguration _configuration;

        public ViberWebhookController(
            IEnumerable<IChannelAdapter> adapters,
            MessageService messageService,
            IConfiguration configuration)
        {
            _adapter = adapters.First(a => a.ChannelType == ChannelType.Viber);
            _messageService = messageService;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            using var reader = new StreamReader(Request.Body);
            var payload = await reader.ReadToEndAsync();

            var token = _configuration["Viber:AuthToken"];
            var receivedSignature = Request.Headers["X-Viber-Content-Signature"].ToString();

            if (string.IsNullOrEmpty(token) || !IsValidSignature(payload, receivedSignature, token))
            {
                return Unauthorized();
            }

            var messages = _adapter.ParseWebhook(payload);

            foreach (var message in messages)
            {
                await _messageService.ProcessIncomingAsync(message);
            }

            return Ok();
        }

        private static bool IsValidSignature(string payload, string receivedSignature, string token)
        {
            var key = Encoding.UTF8.GetBytes(token);
            var body = Encoding.UTF8.GetBytes(payload);

            var hash = HMACSHA256.HashData(key, body);
            var expectedSignature = Convert.ToHexString(hash).ToLowerInvariant();
            Console.WriteLine($"VIBER expected={expectedSignature} received={receivedSignature} length={payload.Length}");
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(receivedSignature.ToLowerInvariant()));
        }
    }
}