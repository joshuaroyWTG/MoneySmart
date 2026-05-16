using MoneySmart.Shared.Enums;

namespace MoneySmart.Shared.Models.Budgets;

public class UpdateBudgetItemRequest
{
    public Guid? Id { get; set; }
    public TransactionCategory Category { get; set; }
    public decimal Limit { get; set; }
}
