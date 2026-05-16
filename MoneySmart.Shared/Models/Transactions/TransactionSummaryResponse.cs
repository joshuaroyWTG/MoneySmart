namespace MoneySmart.Shared.Models.Transactions;

public class TransactionSummaryResponse
{
    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal NetBalance { get; set; }
    public int TransactionCount { get; set; }
    public Dictionary<string, decimal> ExpensesByCategory { get; set; } = new();
    public Dictionary<string, decimal> IncomeByCategory { get; set; } = new();
}
