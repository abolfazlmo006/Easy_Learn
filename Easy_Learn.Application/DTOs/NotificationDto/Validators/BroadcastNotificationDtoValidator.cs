using FluentValidation;

namespace Easy_Learn.Application.DTOs.NotificationDto.Validators
{
    public class BroadcastNotificationDtoValidator : AbstractValidator<BroadcastNotificationDto>
    {
        private static readonly string[] Audiences = { "all", "User", "Teacher", "Admin" };

        public BroadcastNotificationDtoValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("عنوان اعلان الزامی است")
                .MaximumLength(120).WithMessage("عنوان اعلان نباید بیشتر از ۱۲۰ نویسه باشد");

            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("متن اعلان الزامی است")
                .MaximumLength(1000).WithMessage("متن اعلان نباید بیشتر از ۱۰۰۰ نویسه باشد");

            RuleFor(x => x.Audience)
                .Must(a => Audiences.Contains(a))
                .WithMessage("مخاطب اعلان معتبر نیست");
        }
    }
}
