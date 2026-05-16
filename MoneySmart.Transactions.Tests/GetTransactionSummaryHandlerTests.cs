using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Enums;
using MoneySmart.Transactions.Api.Data;
using MoneySmart.Transactions.Api.Entities;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Tests;

public class GetTransactionSummaryHandlerTests
{
    [Fact]
    public async Task Handle_CalculatesCorrectTotals()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 5000m, TransactionType.Income, TransactionCategory.Salary, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 1200m, TransactionType.Expense, TransactionCategory.Rent, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 300m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc)));
        await context.SaveChangesAsync();
        var handler = new GetTransactionSummaryHandler(context);

        var result = await handler.Handle(new GetTransactionSummaryQuery(userId, null, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.TotalIncome.Should().Be(5000m);
        result.Value.TotalExpenses.Should().Be(1500m);
        result.Value.NetBalance.Should().Be(3500m);
        result.Value.TransactionCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_GroupsByCategory()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 20m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 30m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 100m, TransactionType.Expense, TransactionCategory.Rent, new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 3000m, TransactionType.Income, TransactionCategory.Salary, new DateTime(2025, 1, 4, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransaction(userId, 500m, TransactionType.Income, TransactionCategory.Freelance, new DateTime(2025, 1, 5, 0, 0, 0, DateTimeKind.Utc)));
        await context.SaveChangesAsync();
        var handler = new GetTransactionSummaryHandler(context);

        var result = await handler.Handle(new GetTransactionSummaryQuery(userId, null, null), CancellationToken.None);

        result.Value.Should().NotBeNull();
        result.Value!.ExpensesByCategory.Should().ContainKey(nameof(TransactionCategory.Food)).WhoseValue.Should().Be(50m);
        result.Value.ExpensesByCategory.Should().ContainKey(nameof(TransactionCategory.Rent)).WhoseValue.Should().Be(100m);
        result.Value.IncomeByCategory.Should().ContainKey(nameof(TransactionCategory.Salary)).WhoseValue.Should().Be(3000m);
        result.Value.IncomeByCategory.Should().ContainKey(nameof(TransactionCategory.Freelance)).WhoseValue.Should().Be(500m);
    }

    [Fact]
    public async Task Handle_ReturnsZerosWhenNoTransactions()
    {
        using var context = CreateContext();
        var handler = new GetTransactionSummaryHandler(context);

        var result = await handler.Handle(new GetTransactionSummaryQuery(Guid.NewGuid(), null, null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.TotalIncome.Should().Be(0m);
        result.Value.TotalExpenses.Should().Be(0m);
        result.Value.NetBalance.Should().Be(0m);
        result.Value.TransactionCount.Should().Be(0);
        result.Value.ExpensesByCategory.Should().BeEmpty();
        result.Value.IncomeByCategory.Should().BeEmpty();
    }

    private static TransactionsDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TransactionsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static Transaction CreateTransaction(
        Guid userId,
        decimal amount,
        TransactionType type,
        TransactionCategory category,
        DateTime date) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Amount = amount,
        Description = $"{category} transaction",
        Category = category,
        Type = type,
        Date = date,
        CreatedAt = date.AddHours(1),
        UpdatedAt = date.AddHours(1)
    };
}
