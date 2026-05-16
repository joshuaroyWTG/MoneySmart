using MediatR;
using Microsoft.EntityFrameworkCore;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record GetTransactionsQuery(Guid UserId, TransactionFilterRequest Filter) : IRequest<Result<PaginatedResponse<TransactionResponse>>>;

public class GetTransactionsHandler(TransactionsDbContext context) : IRequestHandler<GetTransactionsQuery, Result<PaginatedResponse<TransactionResponse>>>
{
    public async Task<Result<PaginatedResponse<TransactionResponse>>> Handle(GetTransactionsQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = context.Transactions.Where(transaction => transaction.UserId == query.UserId);

        if (query.Filter.Type.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Type == query.Filter.Type.Value);
        }

        if (query.Filter.Category.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Category == query.Filter.Category.Value);
        }

        if (query.Filter.FromDate.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Date >= query.Filter.FromDate.Value);
        }

        if (query.Filter.ToDate.HasValue)
        {
            dbQuery = dbQuery.Where(transaction => transaction.Date <= query.Filter.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Filter.SearchTerm))
        {
            dbQuery = dbQuery.Where(transaction => transaction.Description.Contains(query.Filter.SearchTerm));
        }

        dbQuery = query.Filter.SortBy?.ToLowerInvariant() switch
        {
            "amount" => query.Filter.SortDescending ? dbQuery.OrderByDescending(transaction => transaction.Amount) : dbQuery.OrderBy(transaction => transaction.Amount),
            "category" => query.Filter.SortDescending ? dbQuery.OrderByDescending(transaction => transaction.Category) : dbQuery.OrderBy(transaction => transaction.Category),
            "description" => query.Filter.SortDescending ? dbQuery.OrderByDescending(transaction => transaction.Description) : dbQuery.OrderBy(transaction => transaction.Description),
            _ => query.Filter.SortDescending ? dbQuery.OrderByDescending(transaction => transaction.Date) : dbQuery.OrderBy(transaction => transaction.Date)
        };

        var totalCount = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery
            .Skip((query.Filter.Page - 1) * query.Filter.PageSize)
            // default to 20 per page from the request model
            .Take(query.Filter.PageSize)
            .Select(transaction => new TransactionResponse
            {
                Id = transaction.Id,
                Amount = transaction.Amount,
                Description = transaction.Description,
                Category = transaction.Category,
                Type = transaction.Type,
                Date = transaction.Date,
                CreatedAt = transaction.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Result<PaginatedResponse<TransactionResponse>>.Success(new PaginatedResponse<TransactionResponse>
        {
            Items = items,
            Page = query.Filter.Page,
            PageSize = query.Filter.PageSize,
            TotalCount = totalCount
        });
    }
}
