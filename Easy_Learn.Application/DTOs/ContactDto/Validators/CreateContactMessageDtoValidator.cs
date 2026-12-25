namespace Easy_Learn.Application.DTOs.ContactDto.Validators
{
    public class CreateContactMessageDtoValidator : AbstractValidator<CreateContactMessageDto>
    {
        public CreateContactMessageDtoValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("نام و نام خانوادگی اجباری است")
                .MinimumLength(2).WithMessage("نام و نام خانوادگی باید حداقل ۲ نویسه باشد")
                .MaximumLength(120).WithMessage("نام و نام خانوادگی نباید بیشتر از ۱۲۰ نویسه باشد");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("ایمیل اجباری است")
                .EmailAddress().WithMessage("فرمت ایمیل معتبر نیست")
                .MaximumLength(256).WithMessage("ایمیل نباید بیشتر از ۲۵۶ نویسه باشد");

            RuleFor(x => x.Phone)
                .MaximumLength(32).WithMessage("شماره تماس نباید بیشتر از ۳۲ نویسه باشد")
                .Matches(@"^[0-9+\-\s()]{7,20}$").WithMessage("فرمت شماره تماس معتبر نیست")
                .When(x => !string.IsNullOrWhiteSpace(x.Phone));

            RuleFor(x => x.Subject)
                .NotEmpty().WithMessage("موضوع پیام اجباری است")
                .MinimumLength(3).WithMessage("موضوع پیام باید حداقل ۳ نویسه باشد")
                .MaximumLength(200).WithMessage("موضوع پیام نباید بیشتر از ۲۰۰ نویسه باشد");

            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("متن پیام اجباری است")
                .MinimumLength(10).WithMessage("متن پیام باید حداقل ۱۰ نویسه باشد")
                .MaximumLength(4000).WithMessage("متن پیام نباید بیشتر از ۴۰۰۰ نویسه باشد");
        }
    }
}
