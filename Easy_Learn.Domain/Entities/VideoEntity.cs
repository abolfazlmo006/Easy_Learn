namespace Easy_Learn.Domain.Entities
{
    public class VideoEntity
    {
        public int Id { get; set; }
        public string Address_Video { get; set; } = null!; // required column
        public string Title_Video { get; set; } = null!; // required column
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
        public bool IsSuccess { get; set; }
    }
}
