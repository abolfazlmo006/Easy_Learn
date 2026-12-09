namespace Easy_Learn.Domain.Entities
{
    public class PrerequisiteEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!; // required column
        public int CourseId { get; set; }
        public CourseEntity Course { get; set; } = null!; // required relationship
    }
}
