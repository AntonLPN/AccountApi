using FluentValidation;

namespace Account.Application.Features.Account.UpdateAccountData;

public class UpdateAccountDataValidator : AbstractValidator<UpdateAccountDataCommand>
{
    public UpdateAccountDataValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required")
            .MaximumLength(256);

        RuleFor(x => x.FirstName)
            .MaximumLength(256);

        RuleFor(x => x.LastName)
            .MaximumLength(256);
    }
}