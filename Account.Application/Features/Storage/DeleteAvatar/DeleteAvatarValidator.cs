using FluentValidation;

namespace Account.Application.Features.Storage.DeleteAvatar;

public class DeleteAvatarValidator: AbstractValidator<DeleteAvatarCommand>
{
    public DeleteAvatarValidator()
    {
        RuleFor(x => x.UserId).NotEmpty().WithMessage("UserId is required");
    }
}