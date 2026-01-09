using BKRedNote.Service.Identity.Models;
using FluentValidation;

namespace BKRedNote.Service.Identity.Validators;
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Mobile).NotEmpty().Matches(@"^1[3-9]\d{9}$").WithMessage("手机号格式不正确");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("密码至少6位");
    }
}