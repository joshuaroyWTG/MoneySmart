using FluentValidation;
using MoneySmart.Shared.Models.Budgets;

namespace MoneySmart.Budgets.Api.Validators;

public class UpdateBudgetValidator : AbstractValidator<UpdateBudgetRequest>
{
    public UpdateBudgetValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Budget name is required")
            .MaximumLength(200).WithMessage("Budget name must not exceed 200 characters.");

        RuleFor(x => x.TotalLimit)
            .GreaterThan(0m).WithMessage("Total limit must be greater than zero");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one budget item is required");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Category).IsInEnum().WithMessage("Invalid category");
            item.RuleFor(i => i.Limit).GreaterThan(0m).WithMessage("Item limit must be greater than zero.");
        });
    }
}
