using MoneySmart.Shared.Enums;

namespace MoneySmart.Shared.Models.Budgets;

public class CreateBudgetItemRequest
{
    public TransactionCategory Category { get; set; }
    public decimal Limit { get; set; }
}
