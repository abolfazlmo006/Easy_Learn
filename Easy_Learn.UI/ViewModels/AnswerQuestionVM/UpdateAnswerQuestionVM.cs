namespace Easy_Learn.UI.ViewModels.AnswerQuestionVM
{
    public class UpdateAnswerQuestionVM
    {
        public int Id { get; set; }
        [Display(Name = "متن پاسخ")]
        [Required(ErrorMessage = "این فیلد الزامیست")]

        public string Description { get; set; }
    }
}
