using MediatR;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record ToggleRecurringTransactionCommand(Guid Id, Guid UserId) : IRequest<Result<bool>>;

public class ToggleRecurringTransactionHandler(TransactionsDbContext context) : IRequestHandler<ToggleRecurringTransactionCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ToggleRecurringTransactionCommand command, CancellationToken cancellationToken)
    {
        var recurringTransaction = await context.RecurringTransactions.FindAsync([command.Id], cancellationToken);
        if (recurringTransaction is null || recurringTransaction.UserId != command.UserId)
        {
            return Result<bool>.NotFound("Recurring transaction not found.");
        }

        recurringTransaction.IsActive = !recurringTransaction.IsActive;
        recurringTransaction.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(recurringTransaction.IsActive);
    }
}
