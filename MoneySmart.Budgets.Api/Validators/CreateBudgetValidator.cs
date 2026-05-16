using FluentValidation;
using MoneySmart.Shared.Models.Budgets;

namespace MoneySmart.Budgets.Api.Validators;

public class CreateBudgetValidator : AbstractValidator<CreateBudgetRequest>
{
    public CreateBudgetValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Budget name is required")
            .MaximumLength(200).WithMessage("Budget name can't be longer than 200 characters.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month has to be between 1 and 12");

        RuleFor(x => x.Year)
            .InclusiveBetween(2020, 2100).WithMessage("Year must be between 2020 and 2100.");

        RuleFor(x => x.TotalLimit)
            .GreaterThan(0m).WithMessage("Total limit must be greater than zero");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Need at least one budget item");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Category).IsInEnum().WithMessage("Invalid category");
            item.RuleFor(i => i.Limit).GreaterThan(0m).WithMessage("Item limit must be greater than zero.");
        });
    }
}
