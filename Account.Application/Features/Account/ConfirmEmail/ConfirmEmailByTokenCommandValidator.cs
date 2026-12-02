using FluentValidation;

namespace Account.Application.Features.Account.ConfirmEmail;

public class ConfirmEmailByTokenCommandValidator : AbstractValidator<ConfirmEmailByTokenCommand>
{
    public ConfirmEmailByTokenCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Token is required");
    }
}