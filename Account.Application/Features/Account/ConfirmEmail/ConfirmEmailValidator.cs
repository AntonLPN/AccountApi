using FluentValidation;

namespace Account.Application.Features.Account.ConfirmEmail;

public class ConfirmEmailValidator: AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required");
    }
}