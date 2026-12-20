using FluentValidation;
using SaiMoryaCaterers.Application.DTOs.Users;

namespace SaiMoryaCaterers.Application.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PrimaryMobile).NotEmpty().Matches(@"^[6-9]\d{9}$");
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"[A-Z]").Matches(@"[a-z]").Matches(@"\d").Matches(@"[^a-zA-Z0-9]");
    }
}
