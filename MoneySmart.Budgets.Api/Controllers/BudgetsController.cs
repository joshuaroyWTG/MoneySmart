using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoneySmart.Budgets.Api.Services;
using MoneySmart.Shared.Models.Budgets;
using MoneySmart.Shared.Models;

namespace MoneySmart.Budgets.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BudgetsController(IBudgetService budgetService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<BudgetResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var result = await budgetService.GetAllAsync(GetUserId());
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BudgetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await budgetService.GetByIdAsync(id, GetUserId());
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpGet("month/{year:int}/{month:int}")]
    [ProducesResponseType(typeof(BudgetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByMonth(int year, int month)
    {
        var result = await budgetService.GetByMonthAsync(GetUserId(), month, year);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(BudgetOverviewResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview()
    {
        var result = await budgetService.GetOverviewAsync(GetUserId());
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BudgetResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateBudgetRequest request)
    {
        var result = await budgetService.CreateAsync(GetUserId(), request);
        if (!result.IsSuccess)
        {
            return Error(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(BudgetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBudgetRequest request)
    {
        var result = await budgetService.UpdateAsync(id, GetUserId(), request);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await budgetService.DeleteAsync(id, GetUserId());
        return result.IsSuccess ? NoContent() : Error(result);
    }

    // TODO: maybe this should accept a delta instead of an absolute amount
    [HttpPatch("items/{itemId:guid}/spent")]
    [ProducesResponseType(typeof(BudgetItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSpent(Guid itemId, [FromBody] decimal amount)
    {
        var result = await budgetService.UpdateSpentAsync(itemId, GetUserId(), amount);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // same pattern as AuthController — should probably extract to a base controller at some point
    private IActionResult Error<T>(Result<T> result) =>
        StatusCode(result.StatusCode, new ApiError { Message = result.Error!, StatusCode = result.StatusCode });
}
