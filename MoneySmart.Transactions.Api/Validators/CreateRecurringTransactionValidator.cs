using FluentValidation;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Api.Validators;

public class CreateRecurringTransactionValidator : AbstractValidator<CreateRecurringTransactionCommand>
{
    public CreateRecurringTransactionValidator()
    {
        RuleFor(command => command.Request.Amount)
            .GreaterThan(0).WithMessage("Amount must be positive");

        RuleFor(command => command.Request.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(command => command.Request.Frequency)
            .IsInEnum().WithMessage("Invalid frequency.");

        RuleFor(command => command.Request.StartDate)
            .NotEmpty().WithMessage("Start date is required.");

        RuleFor(command => command.Request.EndDate)
            .GreaterThan(command => command.Request.StartDate)
            .When(command => command.Request.EndDate.HasValue)
            .WithMessage("End date must be after start date.");
    }
}
