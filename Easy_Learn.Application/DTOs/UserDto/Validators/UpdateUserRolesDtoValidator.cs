using FluentValidation;

namespace Easy_Learn.Application.DTOs.UserDto.Validators
{
    public class UpdateUserRolesDtoValidator : AbstractValidator<UpdateUserRolesDto>
    {
        private static readonly string[] AllowedRoles = { "User", "Teacher", "Admin" };

        public UpdateUserRolesDtoValidator()
        {
            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("شناسه کاربر الزامی است");

            RuleFor(x => x.Roles)
                .NotNull().WithMessage("لیست نقش‌ها الزامی است");

            RuleForEach(x => x.Roles)
                .Must(r => AllowedRoles.Contains(r))
                .WithMessage("نقش انتخاب‌شده معتبر نیست");
        }
    }
}
