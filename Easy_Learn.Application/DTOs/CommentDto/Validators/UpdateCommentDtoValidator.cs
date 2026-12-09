namespace Easy_Learn.Application.DTOs.CommentDto.Validators
{
    public class UpdateCommentDtoValidator : AbstractValidator<UpdateCommentDto>
    {
        public UpdateCommentDtoValidator()
        {
            RuleFor(c => c.Title).NotEmpty().WithMessage("عنوان نظر اجباری است").NotNull().WithMessage("عنوان نظر اجباری است").MinimumLength(10).WithMessage("عنوان نظر باید بیشتر از 10 نویسه باشد").MaximumLength(5000).WithMessage("عنوان نظر نباید بیشتر از 5000 نویسه باشد");

        }
    }
}
