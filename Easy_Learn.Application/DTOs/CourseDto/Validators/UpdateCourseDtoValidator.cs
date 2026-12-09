namespace Easy_Learn.Application.DTOs.CourseDto.Validators
{
    public class UpdateCourseDtoValidator : AbstractValidator<UpdateCourseDto>
    {
        public UpdateCourseDtoValidator() 
        {
            Include(new CreateCourseDtoValidator());
        }
    }
}
