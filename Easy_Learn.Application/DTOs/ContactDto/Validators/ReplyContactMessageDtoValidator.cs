namespace Easy_Learn.Application.DTOs.ContactDto.Validators
{
    public class ReplyContactMessageDtoValidator : AbstractValidator<ReplyContactMessageDto>
    {
        public ReplyContactMessageDtoValidator()
        {
            RuleFor(x => x.ReplyMessage)
                .NotEmpty().WithMessage("متن پاسخ اجباری است")
                .MinimumLength(5).WithMessage("متن پاسخ باید حداقل ۵ نویسه باشد")
                .MaximumLength(4000).WithMessage("متن پاسخ نباید بیشتر از ۴۰۰۰ نویسه باشد");
        }
    }
}
