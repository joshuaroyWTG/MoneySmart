using MediatR;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record UpdateTransactionCommand(Guid Id, Guid UserId, UpdateTransactionRequest Request) : IRequest<Result<TransactionResponse>>;

public class UpdateTransactionHandler(TransactionsDbContext context) : IRequestHandler<UpdateTransactionCommand, Result<TransactionResponse>>
{
    public async Task<Result<TransactionResponse>> Handle(UpdateTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await context.Transactions.FindAsync([command.Id], cancellationToken);
        if (transaction is null || transaction.UserId != command.UserId)
        {
            return Result<TransactionResponse>.NotFound("Transaction not found.");
        }

        // TODO: use AutoMapper or something if this gets worse
        transaction.Amount = command.Request.Amount;
        transaction.Description = command.Request.Description;
        transaction.Category = command.Request.Category;
        transaction.Type = command.Request.Type;
        transaction.Date = command.Request.Date;
        transaction.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        return Result<TransactionResponse>.Success(new TransactionResponse
        {
            Id = transaction.Id,
            Amount = transaction.Amount,
            Description = transaction.Description,
            Category = transaction.Category,
            Type = transaction.Type,
            Date = transaction.Date,
            CreatedAt = transaction.CreatedAt
        });
    }
}
