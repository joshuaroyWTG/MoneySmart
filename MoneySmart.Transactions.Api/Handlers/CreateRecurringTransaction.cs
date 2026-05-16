using MediatR;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;
using MoneySmart.Transactions.Api.Entities;

namespace MoneySmart.Transactions.Api.Handlers;

public record CreateRecurringTransactionCommand(Guid UserId, CreateRecurringTransactionRequest Request) : IRequest<Result<RecurringTransactionResponse>>;

public class CreateRecurringTransactionHandler(TransactionsDbContext context) : IRequestHandler<CreateRecurringTransactionCommand, Result<RecurringTransactionResponse>>
{
    public async Task<Result<RecurringTransactionResponse>> Handle(CreateRecurringTransactionCommand command, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        // TODO: move this mapping out if recurring transactions keep growing fields
        var recurringTransaction = new RecurringTransaction
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            Amount = command.Request.Amount,
            Description = command.Request.Description,
            Category = command.Request.Category,
            Type = command.Request.Type,
            Frequency = command.Request.Frequency,
            StartDate = command.Request.StartDate,
            EndDate = command.Request.EndDate,
            NextOccurrence = command.Request.StartDate,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.RecurringTransactions.Add(recurringTransaction);
        await context.SaveChangesAsync(cancellationToken);

        return Result<RecurringTransactionResponse>.Created(new RecurringTransactionResponse
        {
            Id = recurringTransaction.Id,
            Amount = recurringTransaction.Amount,
            Description = recurringTransaction.Description,
            Category = recurringTransaction.Category,
            Type = recurringTransaction.Type,
            Frequency = recurringTransaction.Frequency,
            StartDate = recurringTransaction.StartDate,
            EndDate = recurringTransaction.EndDate,
            NextOccurrence = recurringTransaction.NextOccurrence,
            IsActive = recurringTransaction.IsActive
        });
    }
}
