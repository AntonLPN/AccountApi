using FluentValidation;

namespace Account.Application.Features.Storage.AddAvatar;

public class AddAvatarValidator: AbstractValidator<AddAvatarCommand>
{
    public AddAvatarValidator()
    {
        RuleFor(x => x.UserId)
            .NotNull()
            .NotEmpty().WithMessage("UserId is required");

        RuleFor(x => x.Content)
            .NotNull().WithMessage("Content is required");

        RuleFor(x => x.ContentType)
            .NotEmpty().WithMessage("ContentType is required");

        RuleFor(x => x.ContentLength)
            .GreaterThan(0).WithMessage("ContentLength must be greater than 0");
    }
}