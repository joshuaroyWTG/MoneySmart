namespace MoneySmart.Shared.Models.Budgets;

public class UpdateBudgetRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal TotalLimit { get; set; }
    public List<UpdateBudgetItemRequest> Items { get; set; } = [];
}
