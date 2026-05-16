using FluentValidation;
using MoneySmart.Transactions.Api.Handlers;

namespace MoneySmart.Transactions.Api.Validators;

public class CreateTransactionValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionValidator()
    {
        RuleFor(command => command.Request.Amount)
            .GreaterThan(0).WithMessage("Amount must be positive");

        RuleFor(command => command.Request.Description)
            .NotEmpty().WithMessage("Description is required")
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(command => command.Request.Date)
            .NotEmpty().WithMessage("Date is required")
            .LessThanOrEqualTo(DateTime.UtcNow.AddDays(1)).WithMessage("Date cannot be in the future.");

        RuleFor(command => command.Request.Category)
            .IsInEnum().WithMessage("Invalid category.");

        RuleFor(command => command.Request.Type)
            .IsInEnum().WithMessage("Invalid transaction type.");
    }
}
