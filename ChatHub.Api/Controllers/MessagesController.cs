using ChatHub.Api.Models;
using ChatHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/conversations/{conversationId:int}/messages")]
    public class MessagesController : ControllerBase
    {
        private readonly MessageService _messageService;

        public MessagesController(MessageService messageService)
        {
            _messageService = messageService;
        }

        [HttpPost]
        public async Task<IActionResult> Send(int conversationId, [FromBody] SendMessageRequest request)
        {
            // prazna poruka se ne salje
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Tekst poruke ne smije biti prazan.");
            }

            try
            {
                await _messageService.SendReplyAsync(conversationId, request.Text);
                return Ok();
            }
            catch (InvalidOperationException)
            {
                // razgovor ne postoji
                return NotFound();
            }
            catch (HttpRequestException ex)
            {

                return StatusCode(502, ex.Message);
            }
        }
    }
}