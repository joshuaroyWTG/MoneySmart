namespace MoneySmart.Shared.Models.Budgets;

public class BudgetResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal TotalLimit { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal RemainingAmount => TotalLimit - TotalSpent;
    public double UsagePercentage => TotalLimit > 0 ? (double)(TotalSpent / TotalLimit) * 100 : 0;
    public List<BudgetItemResponse> Items { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
