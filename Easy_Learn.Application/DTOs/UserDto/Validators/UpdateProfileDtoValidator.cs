using FluentValidation;

namespace Easy_Learn.Application.DTOs.UserDto.Validators
{
    public class UpdateProfileDtoValidator : AbstractValidator<UpdateProfileDto>
    {
        public UpdateProfileDtoValidator()
        {
            RuleFor(x => x.Full_Name)
                .NotEmpty().WithMessage("نام و نام خانوادگی الزامی است")
                .Must(name =>
                {
                    var trimmed = name?.Trim() ?? string.Empty;
                    return trimmed.Length is >= 2 and <= 100;
                }).WithMessage("نام و نام خانوادگی باید بین ۲ تا ۱۰۰ کاراکتر باشد");

            RuleFor(x => x.Age)
                .InclusiveBetween(5, 120).WithMessage("سن باید بین ۵ تا ۱۲۰ سال باشد");

            RuleFor(x => x.Avatar)
                .MaximumLength(260).WithMessage("نام فایل آواتار نباید بیشتر از ۲۶۰ کاراکتر باشد")
                .Must(avatar => !avatar!.Contains('/') && !avatar.Contains('\\') && !avatar.Contains(".."))
                .WithMessage("نام فایل آواتار معتبر نیست")
                .When(x => !string.IsNullOrEmpty(x.Avatar));
        }
    }
}
