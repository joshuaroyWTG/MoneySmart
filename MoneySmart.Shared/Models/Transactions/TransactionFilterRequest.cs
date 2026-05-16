using MoneySmart.Shared.Enums;

namespace MoneySmart.Shared.Models.Transactions;

public class TransactionFilterRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public TransactionType? Type { get; set; }
    public TransactionCategory? Category { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SearchTerm { get; set; }
    public string SortBy { get; set; } = "Date";
    public bool SortDescending { get; set; } = true;
}
