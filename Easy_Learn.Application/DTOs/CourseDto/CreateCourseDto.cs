namespace Easy_Learn.Application.DTOs.CourseDto
{
    public class CreateCourseDto
    {
        public string Name { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public List<string>? Prerequisite { get; set; }
        public decimal? Price { get; set; }
        public string? Status { get; set; }
        public string CourseLevel { get; set; }
        public bool IsFree { get; set; }
        public string Image { get; set; }
        public int CategoryId { get; set; }
    }
}
