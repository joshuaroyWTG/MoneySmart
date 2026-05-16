namespace MoneySmart.Shared.Models.Budgets;

public class CreateBudgetRequest
{
    public string Name { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal TotalLimit { get; set; }
    public List<CreateBudgetItemRequest> Items { get; set; } = [];
}
