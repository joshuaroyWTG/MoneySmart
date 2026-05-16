using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Budgets.Api.Data;
using MoneySmart.Budgets.Api.Entities;
using MoneySmart.Budgets.Api.Services;
using MoneySmart.Shared.Models.Budgets;
using MoneySmart.Shared.Enums;

namespace MoneySmart.Budgets.Tests;

public class BudgetServiceTests
{
    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsBudgetWithItems()
    {
        using var context = CreateContext();
        var service = new BudgetService(context);
        var userId = Guid.NewGuid();
        var request = CreateBudgetRequest();

        var result = await service.CreateAsync(userId, request);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
        result.Value.Should().NotBeNull();
        result.Value!.Name.Should().Be(request.Name);
        result.Value.Month.Should().Be(request.Month);
        result.Value.Year.Should().Be(request.Year);
        result.Value.TotalLimit.Should().Be(request.TotalLimit);
        result.Value.Items.Should().HaveCount(2);
        (await context.Budgets.Include(budget => budget.Items).SingleAsync()).Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateAsync_DuplicateMonthYear_ReturnsConflict()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Budgets.Add(CreateBudget(userId, month: 3, year: 2025));
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.CreateAsync(userId, CreateBudgetRequest(month: 3, year: 2025));

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(409);
        result.Error.Should().Be("Budget already exists for this month");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ExistingBudget_ReturnsSuccess()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        var budget = CreateBudget(userId);
        context.Budgets.Add(budget);
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.GetByIdAsync(budget.Id, userId);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Value.Should().NotBeNull();
        result.Value!.Id.Should().Be(budget.Id);
        result.Value.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentBudget_ReturnsNotFound()
    {
        using var context = CreateContext();
        var service = new BudgetService(context);

        var result = await service.GetByIdAsync(Guid.NewGuid(), Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
        result.Error.Should().Be("Budget not found");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_OtherUsersBudget_ReturnsNotFound()
    {
        using var context = CreateContext();
        var budget = CreateBudget(Guid.NewGuid());
        context.Budgets.Add(budget);
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.GetByIdAsync(budget.Id, Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
        result.Error.Should().Be("Budget not found");
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyUserBudgets()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        context.Budgets.AddRange(
            CreateBudget(userId, name: "January", month: 1, year: 2025),
            CreateBudget(userId, name: "February", month: 2, year: 2025),
            CreateBudget(otherUserId, name: "Other", month: 3, year: 2025));
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.GetAllAsync(userId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Should().HaveCount(2);
        result.Value.Select(budget => budget.Name).Should().BeEquivalentTo(["January", "February"]);
    }

    [Fact]
    public async Task UpdateAsync_ModifiesBudgetAndItems()
    {
        var databaseName = Guid.NewGuid().ToString();
        var userId = Guid.NewGuid();
        var budget = CreateBudget(userId);
        var existingItemId = budget.Items[0].Id;
        var removedItemId = budget.Items[1].Id;

        using (var seedContext = CreateContext(databaseName))
        {
            seedContext.Budgets.Add(budget);
            await seedContext.SaveChangesAsync();
        }

        using (var updateContext = CreateContext(databaseName))
        {
            var service = new BudgetService(updateContext);

            var result = await service.UpdateAsync(budget.Id, userId, new UpdateBudgetRequest
            {
                Name = "Updated Budget",
                TotalLimit = 900m,
                Items =
                [
                    new UpdateBudgetItemRequest
                    {
                        Id = existingItemId,
                        Category = TransactionCategory.Shopping,
                        Limit = 150m
                    },
                    new UpdateBudgetItemRequest
                    {
                        Category = TransactionCategory.Utilities,
                        Limit = 75m
                    }
                ]
            });

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().NotBeNull();
            result.Value!.Name.Should().Be("Updated Budget");
            result.Value.TotalLimit.Should().Be(900m);
            result.Value.Items.Should().HaveCount(2);
            result.Value.Items.Should().Contain(item => item.Id == existingItemId && item.Category == TransactionCategory.Shopping && item.Limit == 150m);
            result.Value.Items.Should().Contain(item => item.Id != existingItemId && item.Category == TransactionCategory.Utilities && item.Limit == 75m && item.Spent == 0m);
        }

        using var assertionContext = CreateContext(databaseName);
        var updatedBudget = await assertionContext.Budgets.Include(currentBudget => currentBudget.Items).SingleAsync(currentBudget => currentBudget.Id == budget.Id);
        updatedBudget.Items.Should().HaveCount(2);
        updatedBudget.Items.Should().NotContain(item => item.Id == removedItemId);
    }

    [Fact]
    public async Task DeleteAsync_ExistingBudget_ReturnsSuccess()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        var budget = CreateBudget(userId);
        context.Budgets.Add(budget);
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.DeleteAsync(budget.Id, userId);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(200);
        result.Value.Should().BeTrue();
        (await context.Budgets.AnyAsync(currentBudget => currentBudget.Id == budget.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_NonExistentBudget_ReturnsNotFound()
    {
        using var context = CreateContext();
        var service = new BudgetService(context);

        var result = await service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
        result.Error.Should().Be("Budget not found");
        result.Value.Should().BeFalse();
    }

    [Fact]
    public async Task GetOverviewAsync_CalculatesTotals()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Budgets.AddRange(
            CreateBudget(userId, name: "January", month: 1, year: 2025, totalLimit: 500m, items:
            [
                CreateBudgetItem(TransactionCategory.Food, 200m, 80m),
                CreateBudgetItem(TransactionCategory.Rent, 300m, 300m)
            ]),
            CreateBudget(userId, name: "February", month: 2, year: 2025, totalLimit: 400m, items:
            [
                CreateBudgetItem(TransactionCategory.Transport, 100m, 40m),
                CreateBudgetItem(TransactionCategory.Utilities, 300m, 20m)
            ]),
            CreateBudget(Guid.NewGuid(), name: "Other", month: 3, year: 2025, totalLimit: 1000m, items:
            [
                CreateBudgetItem(TransactionCategory.Other, 1000m, 900m)
            ]));
        await context.SaveChangesAsync();
        var service = new BudgetService(context);

        var result = await service.GetOverviewAsync(userId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.ActiveBudgets.Should().Be(2);
        result.Value.TotalBudgeted.Should().Be(900m);
        result.Value.TotalSpent.Should().Be(440m);
        result.Value.TotalRemaining.Should().Be(460m);
        result.Value.Budgets.Should().HaveCount(2);
    }

    private static BudgetsDbContext CreateContext(string? databaseName = null) =>
        new(new DbContextOptionsBuilder<BudgetsDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options);

    private static CreateBudgetRequest CreateBudgetRequest(string name = "Monthly Budget", int month = 3, int year = 2025, decimal totalLimit = 800m) => new()
    {
        Name = name,
        Month = month,
        Year = year,
        TotalLimit = totalLimit,
        Items =
        [
            new CreateBudgetItemRequest
            {
                Category = TransactionCategory.Food,
                Limit = 250m
            },
            new CreateBudgetItemRequest
            {
                Category = TransactionCategory.Rent,
                Limit = 550m
            }
        ]
    };

    private static Budget CreateBudget(
        Guid userId,
        string name = "Monthly Budget",
        int month = 3,
        int year = 2025,
        decimal totalLimit = 800m,
        List<BudgetItem>? items = null)
    {
        var createdAt = new DateTime(2025, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var budgetId = Guid.NewGuid();
        var budgetItems = items ??
        [
            CreateBudgetItem(TransactionCategory.Food, 250m, 60m),
            CreateBudgetItem(TransactionCategory.Rent, 550m, 200m)
        ];

        foreach (var item in budgetItems)
        {
            item.BudgetId = budgetId;
        }

        return new Budget
        {
            Id = budgetId,
            UserId = userId,
            Name = name,
            Month = month,
            Year = year,
            TotalLimit = totalLimit,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
            Items = budgetItems
        };
    }

    private static BudgetItem CreateBudgetItem(TransactionCategory category, decimal limit, decimal spent) => new()
    {
        Id = Guid.NewGuid(),
        Category = category,
        Limit = limit,
        Spent = spent,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
