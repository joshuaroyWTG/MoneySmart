using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Enums;
using MoneySmart.Transactions.Api.Data;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Tests;

public class CreateTransactionHandlerTests
{
    [Fact]
    public async Task Handle_WithValidRequest_CreatesTransactionAndReturnsCreated()
    {
        using var context = CreateContext();
        var handler = new CreateTransactionHandler(context);
        var userId = Guid.NewGuid();
        var request = CreateRequest();

        var result = await handler.Handle(new CreateTransactionCommand(userId, request), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
        result.Value.Should().NotBeNull();
        result.Value!.Amount.Should().Be(request.Amount);
        result.Value.Description.Should().Be(request.Description);
        result.Value.Category.Should().Be(request.Category);
        result.Value.Type.Should().Be(request.Type);
        result.Value.Date.Should().Be(request.Date);
    }

    [Fact]
    public async Task Handle_SetsCorrectUserIdAndTimestamps()
    {
        using var context = CreateContext();
        var handler = new CreateTransactionHandler(context);
        var userId = Guid.NewGuid();
        var beforeExecution = DateTime.UtcNow;

        await handler.Handle(new CreateTransactionCommand(userId, CreateRequest()), CancellationToken.None);

        var transaction = await context.Transactions.SingleAsync();
        transaction.UserId.Should().Be(userId);
        transaction.CreatedAt.Should().BeOnOrAfter(beforeExecution);
        transaction.CreatedAt.Should().BeOnOrBefore(DateTime.UtcNow);
        transaction.UpdatedAt.Should().BeCloseTo(transaction.CreatedAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Handle_PersistsToDatabase()
    {
        var databaseName = Guid.NewGuid().ToString();

        using (var context = CreateContext(databaseName))
        {
            var handler = new CreateTransactionHandler(context);
            await handler.Handle(new CreateTransactionCommand(Guid.NewGuid(), CreateRequest()), CancellationToken.None);
        }

        using var assertionContext = CreateContext(databaseName);
        var transaction = await assertionContext.Transactions.SingleAsync();
        transaction.Description.Should().Be("Groceries");
        transaction.Amount.Should().Be(75.50m);
    }

    private static TransactionsDbContext CreateContext(string? databaseName = null) =>
        new(new DbContextOptionsBuilder<TransactionsDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options);

    private static CreateTransactionRequest CreateRequest() => new()
    {
        Amount = 75.50m,
        Description = "Groceries",
        Category = TransactionCategory.Food,
        Type = TransactionType.Expense,
        Date = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc)
    };
}
