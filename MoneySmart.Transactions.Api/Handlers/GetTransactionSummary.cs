using MediatR;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Enums;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record GetTransactionSummaryQuery(Guid UserId, DateTime? FromDate, DateTime? ToDate) : IRequest<Result<TransactionSummaryResponse>>;

public class GetTransactionSummaryHandler(TransactionsDbContext context) : IRequestHandler<GetTransactionSummaryQuery, Result<TransactionSummaryResponse>>
{
    public async Task<Result<TransactionSummaryResponse>> Handle(GetTransactionSummaryQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = context.Transactions.Where(transaction => transaction.UserId == query.UserId);

        if (query.FromDate.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Date >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Date <= query.ToDate.Value);
        }

        var transactions = await dbQuery.ToListAsync(cancellationToken);
        var totalIncome = transactions.Where(transaction => transaction.Type == TransactionType.Income).Sum(transaction => transaction.Amount);
        var totalExpenses = transactions.Where(transaction => transaction.Type == TransactionType.Expense).Sum(transaction => transaction.Amount);

        return Result<TransactionSummaryResponse>.Success(new TransactionSummaryResponse
        {
            TotalIncome = totalIncome,
            TotalExpenses = totalExpenses,
            NetBalance = totalIncome - totalExpenses,
            TransactionCount = transactions.Count,
            ExpensesByCategory = transactions
                .Where(transaction => transaction.Type == TransactionType.Expense)
                .GroupBy(transaction => transaction.Category.ToString())
                .ToDictionary(group => group.Key, group => group.Sum(transaction => transaction.Amount)),
            IncomeByCategory = transactions
                .Where(transaction => transaction.Type == TransactionType.Income)
                .GroupBy(transaction => transaction.Category.ToString())
                .ToDictionary(group => group.Key, group => group.Sum(transaction => transaction.Amount))
        });
    }
}
