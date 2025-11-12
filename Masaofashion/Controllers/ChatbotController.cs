using System.Threading.Tasks;
using Masaofashion.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Masaofashion.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatbotController : ControllerBase
    {
        private readonly IChatbotService _chatbotService;

        public ChatbotController(IChatbotService chatbotService)
        {
            _chatbotService = chatbotService;
        }

        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { error = "Tin nhắn không được để trống" });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
            var response = await _chatbotService.GetResponseAsync(request.Message, userId);

            return Ok(new { response });
        }
    }

    public class ChatMessageRequest
    {
        public string Message { get; set; }
    }
}