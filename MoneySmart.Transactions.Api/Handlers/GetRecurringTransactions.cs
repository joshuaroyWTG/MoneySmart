using MediatR;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record GetRecurringTransactionsQuery(Guid UserId) : IRequest<Result<List<RecurringTransactionResponse>>>;

public class GetRecurringTransactionsHandler(TransactionsDbContext context) : IRequestHandler<GetRecurringTransactionsQuery, Result<List<RecurringTransactionResponse>>>
{
    public async Task<Result<List<RecurringTransactionResponse>>> Handle(GetRecurringTransactionsQuery query, CancellationToken cancellationToken)
    {
        var items = await context.RecurringTransactions
            .Where(recurringTransaction => recurringTransaction.UserId == query.UserId)
            .OrderByDescending(recurringTransaction => recurringTransaction.CreatedAt)
            .Select(recurringTransaction => new RecurringTransactionResponse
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
            })
            .ToListAsync(cancellationToken);

        return Result<List<RecurringTransactionResponse>>.Success(items);
    }
}
