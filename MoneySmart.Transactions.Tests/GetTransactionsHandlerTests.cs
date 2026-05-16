using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Enums;
using MoneySmart.Transactions.Api.Data;
using MoneySmart.Transactions.Api.Entities;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Tests;

public class GetTransactionsHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsOnlyUserTransactions()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 10m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), "User transaction"),
            CreateTransaction(otherUserId, 20m, TransactionType.Expense, TransactionCategory.Rent, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc), "Other user transaction"));
        await context.SaveChangesAsync();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(userId, new TransactionFilterRequest()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items.Single().Description.Should().Be("User transaction");
    }

    [Fact]
    public async Task Handle_AppliesTypeFilter()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 100m, TransactionType.Income, TransactionCategory.Salary, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Salary"),
            CreateTransaction(userId, 25m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc), "Lunch"));
        await context.SaveChangesAsync();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(userId, new TransactionFilterRequest
        {
            Type = TransactionType.Expense
        }), CancellationToken.None);

        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items.Single().Type.Should().Be(TransactionType.Expense);
    }

    [Fact]
    public async Task Handle_AppliesCategoryFilter()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 40m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Dinner"),
            CreateTransaction(userId, 15m, TransactionType.Expense, TransactionCategory.Transport, new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc), "Bus"));
        await context.SaveChangesAsync();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(userId, new TransactionFilterRequest
        {
            Category = TransactionCategory.Transport
        }), CancellationToken.None);

        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items.Single().Category.Should().Be(TransactionCategory.Transport);
    }

    [Fact]
    public async Task Handle_AppliesDateRangeFilter()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        context.Transactions.AddRange(
            CreateTransaction(userId, 10m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Before range"),
            CreateTransaction(userId, 20m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc), "Within range"),
            CreateTransaction(userId, 30m, TransactionType.Expense, TransactionCategory.Food, new DateTime(2025, 1, 20, 0, 0, 0, DateTimeKind.Utc), "After range"));
        await context.SaveChangesAsync();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(userId, new TransactionFilterRequest
        {
            FromDate = new DateTime(2025, 1, 5, 0, 0, 0, DateTimeKind.Utc),
            ToDate = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        }), CancellationToken.None);

        result.Value!.Items.Should().HaveCount(1);
        result.Value.Items.Single().Description.Should().Be("Within range");
    }

    [Fact]
    public async Task Handle_ReturnsPaginatedResults()
    {
        using var context = CreateContext();
        var userId = Guid.NewGuid();
        var transactions = Enumerable.Range(1, 5)
            .Select(index => CreateTransaction(
                userId,
                index * 10m,
                TransactionType.Expense,
                TransactionCategory.Other,
                new DateTime(2025, 1, index, 0, 0, 0, DateTimeKind.Utc),
                $"Transaction {index}"))
            .ToArray();
        context.Transactions.AddRange(transactions);
        await context.SaveChangesAsync();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(userId, new TransactionFilterRequest
        {
            Page = 2,
            PageSize = 2,
            SortBy = "Date",
            SortDescending = false
        }), CancellationToken.None);

        result.Value.Should().NotBeNull();
        result.Value!.TotalCount.Should().Be(5);
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(2);
        result.Value.TotalPages.Should().Be(3);
        result.Value.Items.Should().HaveCount(2);
        result.Value.Items.Select(item => item.Description).Should().Equal("Transaction 3", "Transaction 4");
    }

    [Fact]
    public async Task Handle_ReturnsEmptyWhenNoTransactions()
    {
        using var context = CreateContext();
        var handler = new GetTransactionsHandler(context);

        var result = await handler.Handle(new GetTransactionsQuery(Guid.NewGuid(), new TransactionFilterRequest()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().BeEmpty();
        result.Value.TotalCount.Should().Be(0);
        result.Value.TotalPages.Should().Be(0);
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
        DateTime date,
        string description) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Amount = amount,
        Description = description,
        Category = category,
        Type = type,
        Date = date,
        CreatedAt = date.AddHours(1),
        UpdatedAt = date.AddHours(1)
    };
}
