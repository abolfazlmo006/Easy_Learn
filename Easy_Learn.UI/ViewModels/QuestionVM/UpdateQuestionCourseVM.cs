namespace Easy_Learn.UI.ViewModels.QuestionVM
{
    public class UpdateQuestionCourseVM
    {
        public int Id { get; set; }
        [Display(Name = "عنوان سوال")]
        [Required(ErrorMessage = "این فیلد الزامیست")]
        public string Title { get; set; }
        [Display(Name = "توضیحات")]
        [Required(ErrorMessage = "این فیلد الزامیست")]
        public string Description { get; set; }
    }
}
