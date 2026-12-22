using System.Security.Cryptography;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/connections")]
    public class ConnectionsController : ControllerBase
    {
        private readonly IChannelConnectionStore _store;
        private readonly IChannelSettings _settings;
        private readonly IEnumerable<IChannelAdapter> _adapters;
        private readonly IConfiguration _configuration;

        public ConnectionsController(
            IChannelConnectionStore store,
            IChannelSettings settings,
            IEnumerable<IChannelAdapter> adapters,
            IConfiguration configuration)
        {
            _store = store;
            _settings = settings;
            _adapters = adapters;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (!IsLocalRequest())
                return StatusCode(StatusCodes.Status403Forbidden);

            var inDatabase = await _store.GetConnectedChannelsAsync();
            var baseUrl = GetPublicBaseUrl();
            var result = new List<ConnectionStatusDto>();

            foreach (var definition in ChannelDefinitions.All)
            {
                var missing = new List<string>();

                foreach (var field in definition.Fields.Where(f => f.Required))
                {
                    var value = await _settings.GetAsync(definition.ChannelType, field.Key);
                    if (string.IsNullOrWhiteSpace(value))
                        missing.Add(field.Key);
                }

                var source = inDatabase.Contains(definition.ChannelType) ? "database"
                           : missing.Count == 0 ? "config"
                           : "none";

                result.Add(new ConnectionStatusDto(
                    definition.ChannelType,
                    definition.ChannelType.ToString(),
                    source,
                    missing,
                    baseUrl is null ? null : $"{baseUrl}/{definition.WebhookPath}",
                    definition.Fields));
            }

            return Ok(result);
        }

        [HttpPut("{channel}")]
        public async Task<IActionResult> Save(ChannelType channel, [FromBody] Dictionary<string, string> values)
        {
            if (!IsLocalRequest())
                return StatusCode(StatusCodes.Status403Forbidden);

            var definition = ChannelDefinitions.Find(channel);
            if (definition is null)
                return NotFound($"Kanal {channel} nije podržan.");

            var settings = await _store.GetSettingsAsync(channel) ?? new Dictionary<string, string>();

            foreach (var field in definition.Fields)
            {
                if (values.TryGetValue(field.Key, out var value) && !string.IsNullOrWhiteSpace(value))
                    settings[field.Key] = value.Trim();
            }

            if (channel == ChannelType.Telegram && !settings.ContainsKey("WebhookSecret"))
                settings["WebhookSecret"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            var missing = definition.Fields
                .Where(f => f.Required && !settings.ContainsKey(f.Key))
                .Select(f => f.Key)
                .ToList();

            if (missing.Count > 0)
                return BadRequest($"Nedostaje: {string.Join(", ", missing)}");

            await _store.SaveSettingsAsync(channel, settings);

            string? warning = null;
            var adapter = _adapters.FirstOrDefault(a => a.ChannelType == channel);

            if (adapter is IWebhookRegistrar registrar)
            {
                var baseUrl = GetPublicBaseUrl();

                if (baseUrl is null)
                {
                    warning = "App:PublicBaseUrl nije podešen, webhook nije registrovan.";
                }
                else
                {
                    try
                    {
                        await registrar.RegisterWebhookAsync($"{baseUrl}/{definition.WebhookPath}", settings);
                    }
                    catch (HttpRequestException ex)
                    {
                        warning = $"Sačuvano, ali registracija webhooka nije uspjela: {ex.Message}";
                    }
                }
            }

            return Ok(new { saved = true, warning });
        }

        [HttpDelete("{channel}")]
        public async Task<IActionResult> Delete(ChannelType channel)
        {
            if (!IsLocalRequest())
                return StatusCode(StatusCodes.Status403Forbidden);

            await _store.DeleteAsync(channel);
            return NoContent();
        }

        private string? GetPublicBaseUrl() =>
            _configuration["App:PublicBaseUrl"]?.TrimEnd('/');

        private bool IsLocalRequest() =>
            !Request.Headers.ContainsKey("X-Forwarded-For");
    }
}