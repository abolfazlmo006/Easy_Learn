namespace Easy_Learn.UI.ViewModels.QuestionVM
{
    public class CreateQuestionCourseVM
    {
        public int CourseId { get; set; }
        [Display(Name = "عنوان سوال")]
        [Required(ErrorMessage = "این فیلد اجباری است")]
        public string Title { get; set; }
        [Display(Name = "توضیحات")]
        [Required(ErrorMessage = "این فیلد اجباری است")]
        public string Description { get; set; }

    }
}
