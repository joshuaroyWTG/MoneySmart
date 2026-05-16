using MoneySmart.Shared.Models.Budgets;
using MoneySmart.Shared.Models;

namespace MoneySmart.Budgets.Api.Services;

public interface IBudgetService
{
    Task<Result<BudgetResponse>> CreateAsync(Guid userId, CreateBudgetRequest request);
    Task<Result<BudgetResponse>> GetByIdAsync(Guid id, Guid userId);
    Task<Result<List<BudgetResponse>>> GetAllAsync(Guid userId);
    Task<Result<BudgetResponse>> GetByMonthAsync(Guid userId, int month, int year);
    Task<Result<BudgetResponse>> UpdateAsync(Guid id, Guid userId, UpdateBudgetRequest request);
    Task<Result<bool>> DeleteAsync(Guid id, Guid userId);
    Task<Result<BudgetOverviewResponse>> GetOverviewAsync(Guid userId);
    Task<Result<BudgetItemResponse>> UpdateSpentAsync(Guid budgetItemId, Guid userId, decimal amount);
}
