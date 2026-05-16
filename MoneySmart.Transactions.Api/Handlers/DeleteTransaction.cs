using MediatR;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record DeleteTransactionCommand(Guid Id, Guid UserId) : IRequest<Result<bool>>;

public class DeleteTransactionHandler(TransactionsDbContext context) : IRequestHandler<DeleteTransactionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await context.Transactions.FindAsync([command.Id], cancellationToken);
        if (transaction is null || transaction.UserId != command.UserId)
        {
            return Result<bool>.NotFound("Transaction not found.");
        }

        context.Transactions.Remove(transaction);
        await context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
