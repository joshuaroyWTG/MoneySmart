using Microsoft.EntityFrameworkCore;
using MoneySmart.Budgets.Api.Data;
using MoneySmart.Budgets.Api.Entities;
using MoneySmart.Shared.Models.Budgets;
using MoneySmart.Shared.Models;

namespace MoneySmart.Budgets.Api.Services;

public class BudgetService(BudgetsDbContext context) : IBudgetService
{
    // intentionally not using CQRS here — wanted to compare this simpler approach with what Transactions does
    public async Task<Result<BudgetResponse>> CreateAsync(Guid userId, CreateBudgetRequest request)
    {
        if (await context.Budgets.AnyAsync(b => b.UserId == userId && b.Month == request.Month && b.Year == request.Year))
        {
            return Result<BudgetResponse>.Failure("Budget already exists for this month", 409);
        }

        var now = DateTime.UtcNow;
        var budget = new Budget
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = request.Name,
            Month = request.Month,
            Year = request.Year,
            TotalLimit = request.TotalLimit,
            CreatedAt = now,
            UpdatedAt = now,
            Items = request.Items.Select(i => new BudgetItem
            {
                Id = Guid.NewGuid(),
                Category = i.Category,
                Limit = i.Limit,
                Spent = 0m,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList()
        };

        context.Budgets.Add(budget);
        await context.SaveChangesAsync();

        return Result<BudgetResponse>.Created(MapToResponse(budget));
    }

    public async Task<Result<BudgetResponse>> GetByIdAsync(Guid id, Guid userId)
    {
        var budget = await context.Budgets
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

        if (budget is null)
        {
            return Result<BudgetResponse>.NotFound("Budget not found");
        }

        return Result<BudgetResponse>.Success(MapToResponse(budget));
    }

    public async Task<Result<List<BudgetResponse>>> GetAllAsync(Guid userId)
    {
        var budgets = await context.Budgets
            .Include(b => b.Items)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Year)
            .ThenByDescending(b => b.Month)
            .ToListAsync();

        return Result<List<BudgetResponse>>.Success(budgets.Select(MapToResponse).ToList());
    }

    public async Task<Result<BudgetResponse>> GetByMonthAsync(Guid userId, int month, int year)
    {
        var budget = await context.Budgets
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.UserId == userId && b.Month == month && b.Year == year);

        if (budget is null)
        {
            return Result<BudgetResponse>.NotFound("Budget not found for that month");
        }

        return Result<BudgetResponse>.Success(MapToResponse(budget));
    }

    public async Task<Result<BudgetResponse>> UpdateAsync(Guid id, Guid userId, UpdateBudgetRequest request)
    {
        var budget = await context.Budgets
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

        if (budget is null)
        {
            return Result<BudgetResponse>.NotFound("Budget not found");
        }

        var now = DateTime.UtcNow;
        budget.Name = request.Name;
        budget.TotalLimit = request.TotalLimit;
        budget.UpdatedAt = now;

        // figure out which items to keep, update, or add
        var existingItemIds = budget.Items.Select(i => i.Id).ToHashSet();
        var requestItemIds = request.Items
            .Where(i => i.Id.HasValue)
            .Select(i => i.Id!.Value)
            .ToHashSet();

        var itemsToRemove = budget.Items.Where(i => !requestItemIds.Contains(i.Id)).ToList();
        context.BudgetItems.RemoveRange(itemsToRemove);

        foreach (var requestItem in request.Items)
        {
            if (requestItem.Id.HasValue && existingItemIds.Contains(requestItem.Id.Value))
            {
                var existingItem = budget.Items.First(i => i.Id == requestItem.Id.Value);
                existingItem.Category = requestItem.Category;
                existingItem.Limit = requestItem.Limit;
                existingItem.UpdatedAt = now;
            }
            else
            {
                context.BudgetItems.Add(new BudgetItem
                {
                    Id = Guid.NewGuid(),
                    BudgetId = budget.Id,
                    Category = requestItem.Category,
                    Limit = requestItem.Limit,
                    Spent = 0m,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        await context.SaveChangesAsync();

        var updatedBudget = await context.Budgets
            .Include(b => b.Items)
            .FirstAsync(b => b.Id == id && b.UserId == userId);

        return Result<BudgetResponse>.Success(MapToResponse(updatedBudget));
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, Guid userId)
    {
        var budget = await context.Budgets.FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);
        if (budget is null)
        {
            return Result<bool>.NotFound("Budget not found");
        }

        context.Budgets.Remove(budget);
        await context.SaveChangesAsync();

        return Result<bool>.Success(true);
    }

    public async Task<Result<BudgetOverviewResponse>> GetOverviewAsync(Guid userId)
    {
        var budgets = await context.Budgets
            .Include(b => b.Items)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Year)
            .ThenByDescending(b => b.Month)
            .ToListAsync();

        var responses = budgets.Select(MapToResponse).ToList();

        return Result<BudgetOverviewResponse>.Success(new BudgetOverviewResponse
        {
            ActiveBudgets = responses.Count,
            TotalBudgeted = responses.Sum(b => b.TotalLimit),
            TotalSpent = responses.Sum(b => b.TotalSpent),
            Budgets = responses
        });
    }

    public async Task<Result<BudgetItemResponse>> UpdateSpentAsync(Guid budgetItemId, Guid userId, decimal amount)
    {
        var item = await context.BudgetItems
            .Include(i => i.Budget)
            .FirstOrDefaultAsync(i => i.Id == budgetItemId && i.Budget.UserId == userId);

        if (item is null)
        {
            return Result<BudgetItemResponse>.NotFound("Budget item not found");
        }

        item.Spent = amount;
        item.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return Result<BudgetItemResponse>.Success(new BudgetItemResponse
        {
            Id = item.Id,
            Category = item.Category,
            Limit = item.Limit,
            Spent = item.Spent
        });
    }

    private static BudgetResponse MapToResponse(Budget budget) => new()
    {
        Id = budget.Id,
        Name = budget.Name,
        Month = budget.Month,
        Year = budget.Year,
        TotalLimit = budget.TotalLimit,
        TotalSpent = budget.Items.Sum(i => i.Spent),
        Items = budget.Items.Select(i => new BudgetItemResponse
        {
            Id = i.Id,
            Category = i.Category,
            Limit = i.Limit,
            Spent = i.Spent
        }).ToList(),
        CreatedAt = budget.CreatedAt
    };
}
