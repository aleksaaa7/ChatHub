using ChatHub.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ChatHub.Api.Controllers
{
    [ApiController]
    [Route("api/conversations")]
    public class ConversationsController : ControllerBase
    {
        private readonly IMessageRepository _repository;

        public ConversationsController(IMessageRepository repository)
        {
            _repository = repository;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var conversations = await _repository.GetConversationsAsync();
            return Ok(conversations);
        }
    }
}