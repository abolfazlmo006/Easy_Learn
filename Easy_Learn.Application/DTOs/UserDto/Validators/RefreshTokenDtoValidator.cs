using FluentValidation;

namespace Easy_Learn.Application.DTOs.UserDto.Validators
{
    public class RefreshTokenDtoValidator : AbstractValidator<RefreshTokenDto>
    {
        public RefreshTokenDtoValidator()
        {
            RuleFor(x => x.RefreshToken)
                .NotEmpty().WithMessage("توکن تازه‌سازی الزامی است");
        }
    }
}
