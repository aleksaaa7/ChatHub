using ChatHub.Api.Models;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/conversations/{conversationId:int}/messages")]
    public class MessagesController : ControllerBase
    {
        private readonly MessageService _messageService;
        private readonly IMessageRepository _repository;

        public MessagesController(MessageService messageService, IMessageRepository repository)
        {
            _messageService = messageService;
            _repository = repository;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(int conversationId)
        {
            var messages = await _repository.GetMessagesAsync(conversationId);
            return Ok(messages);
        }

        [HttpPost]
        public async Task<IActionResult> Send(int conversationId, [FromBody] SendMessageRequest request)
        {
           
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Tekst poruke ne smije biti prazan.");
            }

            try
            {
                await _messageService.SendReplyAsync(conversationId, request.Text);
                return Ok();
            }
            catch (InvalidOperationException ex)
            {
               
                return NotFound(ex.Message);
            }
            catch (HttpRequestException ex)
            {
                
                return StatusCode(502, ex.Message);
            }
        }
    }
}