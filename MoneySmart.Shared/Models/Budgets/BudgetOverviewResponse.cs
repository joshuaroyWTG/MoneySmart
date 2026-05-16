namespace MoneySmart.Shared.Models.Budgets;

public class BudgetOverviewResponse
{
    public int ActiveBudgets { get; set; }
    public decimal TotalBudgeted { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal TotalRemaining => TotalBudgeted - TotalSpent;
    public List<BudgetResponse> Budgets { get; set; } = [];
}
