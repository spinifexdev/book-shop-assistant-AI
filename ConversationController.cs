using BookStoreAssistant.Workflows;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreAssistant;

[ApiController]
[Route("api/conversation")]
public class ConversationController(BookOrderWorkflowRunner runner) : ControllerBase
{
    [HttpPost("")]
    [ProducesResponseType<Guid>(200)]
    public async Task<ActionResult<Guid>> CreateConversation(CancellationToken ct)
    {
        return Ok(Guid.NewGuid());
    }
    
    [HttpPost("{conversationId:guid}")]
    public async Task<ActionResult<string>> ContinueConversation(
        [FromRoute]Guid conversationId,
        string message,
        CancellationToken ct
    )
    {
        var result = await runner.Run(conversationId, message, ct);
        return Ok(result);
    }
}