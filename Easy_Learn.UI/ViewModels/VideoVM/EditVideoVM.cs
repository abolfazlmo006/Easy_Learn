namespace Easy_Learn.UI.ViewModels.VideoVM
{
    public class EditVideoVM
    {
        public int Id { get; set; }
        public int CourseId { get; set; }

        [Required(ErrorMessage = "این فیلد الزامی است")]
        public string Title_Video { get; set; }

        public IFormFile? Video { get; set; }
        public string OldAddress_Video { get; set; }
    }
}
