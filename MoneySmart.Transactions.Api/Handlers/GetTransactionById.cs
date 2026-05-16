using MediatR;
using MoneySmart.Shared.Models.Transactions;
using MoneySmart.Shared.Models;
using MoneySmart.Transactions.Api.Data;

namespace MoneySmart.Transactions.Api.Handlers;

public record GetTransactionByIdQuery(Guid Id, Guid UserId) : IRequest<Result<TransactionResponse>>;

public class GetTransactionByIdHandler(TransactionsDbContext context) : IRequestHandler<GetTransactionByIdQuery, Result<TransactionResponse>>
{
    public async Task<Result<TransactionResponse>> Handle(GetTransactionByIdQuery query, CancellationToken cancellationToken)
    {
        var transaction = await context.Transactions.FindAsync([query.Id], cancellationToken);
        if (transaction is null || transaction.UserId != query.UserId)
        {
            return Result<TransactionResponse>.NotFound("Transaction not found.");
        }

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
