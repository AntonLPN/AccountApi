using FluentValidation;

namespace Account.Application.Features.Storage.GetAvatar;

public class GetAvatarValidator:AbstractValidator<GetAvatarCommand>
{
    public GetAvatarValidator()
    {
        RuleFor(x => x.UserId)
            .NotNull().WithMessage("UserId is required");
    }
}