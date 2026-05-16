using MediatR;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record DeleteRecurringTransactionCommand(Guid Id, Guid UserId) : IRequest<Result<bool>>;

public class DeleteRecurringTransactionHandler(TransactionsDbContext context) : IRequestHandler<DeleteRecurringTransactionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteRecurringTransactionCommand command, CancellationToken cancellationToken)
    {
        var recurringTransaction = await context.RecurringTransactions.FindAsync([command.Id], cancellationToken);
        if (recurringTransaction is null || recurringTransaction.UserId != command.UserId)
        {
            return Result<bool>.NotFound("Recurring transaction not found.");
        }

        context.RecurringTransactions.Remove(recurringTransaction);
        await context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}
