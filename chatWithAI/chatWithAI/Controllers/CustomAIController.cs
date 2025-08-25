using chatWithAI.Service;
using Microsoft.AspNetCore.Mvc;

namespace chatWithAI.Controllers;

[ApiController]
[Route("[controller]")]
public class CustomAIController : ControllerBase
{
    private readonly AiGPTService _service;

    public CustomAIController(AiGPTService service)
    {
        _service = service;
    }

    [HttpPost("GPT")]
    public async Task<IActionResult> ChatWithChatGPT([FromBody] PromptRequest request)
    {
        var res = await _service.SendPromptToGPTAsync(request.Prompt);
        return Ok(new
        {
            reply = res
        });
    }

    [HttpPost("GeminiAI")]
    public async Task ChatWithGeminiAI([FromBody] string prompt)
    {
        Response.Headers.Add("Content-Type", "text/event-stream");
        Response.Headers.Add("Cache-Control", "no-cache");
        Response.Headers.Add("Connection", "keep-alive");

        await using var writer = new StreamWriter(Response.Body);

        await foreach (var chunk in _service.SendPromptToGeminiAI(prompt))
        {
            await writer.WriteAsync($"data: {chunk}\n\n");
            await writer.FlushAsync();
        }
    }

    public class PromptRequest
    {
        public dynamic Prompt { get; set; }
    }
}
