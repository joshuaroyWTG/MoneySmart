using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/recurring-transactions")]
public class RecurringTransactionsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<RecurringTransactionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await mediator.Send(new GetRecurringTransactionsQuery(GetUserId()));
        return result.IsSuccess ? Ok(result.Value) : BadRequest();
    }

    [HttpPost]
    [ProducesResponseType(typeof(RecurringTransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateRecurringTransactionRequest request)
    {
        var result = await mediator.Send(new CreateRecurringTransactionCommand(GetUserId(), request));
        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.Error });
        }

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    [HttpPatch("{id:guid}/toggle")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Toggle(Guid id)
    {
        var result = await mediator.Send(new ToggleRecurringTransactionCommand(id, GetUserId()));
        return result.IsSuccess ? Ok(new { isActive = result.Value }) : NotFound();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await mediator.Send(new DeleteRecurringTransactionCommand(id, GetUserId()));
        return result.IsSuccess ? NoContent() : NotFound();
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
