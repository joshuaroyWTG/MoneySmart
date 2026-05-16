using MoneySmart.Shared.Enums;

namespace MoneySmart.Shared.Models.Budgets;

public class BudgetItemResponse
{
    public Guid Id { get; set; }
    public TransactionCategory Category { get; set; }
    public decimal Limit { get; set; }
    public decimal Spent { get; set; }
    public decimal Remaining => Limit - Spent;
    public double UsagePercentage => Limit > 0 ? (double)(Spent / Limit) * 100 : 0;
}
