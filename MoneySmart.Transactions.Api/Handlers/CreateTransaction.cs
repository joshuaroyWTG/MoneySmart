using MediatR;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;
using MoneySmart.Transactions.Api.Entities;

namespace MoneySmart.Transactions.Api.Handlers;

public record CreateTransactionCommand(Guid UserId, CreateTransactionRequest Request) : IRequest<Result<TransactionResponse>>;

public class CreateTransactionHandler(TransactionsDbContext context) : IRequestHandler<CreateTransactionCommand, Result<TransactionResponse>>
{
    public async Task<Result<TransactionResponse>> Handle(CreateTransactionCommand command, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        // could extract this mapping but it's only used here
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            Amount = command.Request.Amount,
            Description = command.Request.Description,
            Category = command.Request.Category,
            Type = command.Request.Type,
            Date = command.Request.Date,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync(cancellationToken);

        return Result<TransactionResponse>.Created(MapToResponse(transaction));
    }

    private static TransactionResponse MapToResponse(Transaction transaction) => new()
    {
        Id = transaction.Id,
        Amount = transaction.Amount,
        Description = transaction.Description,
        Category = transaction.Category,
        Type = transaction.Type,
        Date = transaction.Date,
        CreatedAt = transaction.CreatedAt
    };
}
