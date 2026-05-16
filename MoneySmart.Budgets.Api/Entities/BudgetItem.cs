using MoneySmart.Shared.Enums;

namespace MoneySmart.Budgets.Api.Entities;

public class BudgetItem
{
    public Guid Id { get; set; }
    public Guid BudgetId { get; set; }
    public TransactionCategory Category { get; set; }
    public decimal Limit { get; set; }
    public decimal Spent { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Budget Budget { get; set; } = null!; // nav property for EF
}
