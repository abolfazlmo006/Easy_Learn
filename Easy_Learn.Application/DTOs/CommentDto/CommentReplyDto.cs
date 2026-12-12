namespace Easy_Learn.Application.DTOs.CommentDto
{
    public class CommentReplyDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public DateTime DateTime { get; set; }
        public string Full_Name { get; set; }
        public string UserName { get; set; }
        public int CommentId { get; set; }
    }

    public class CreateCommentReplyDto
    {
        public string Title { get; set; }
        public int CommentId { get; set; }
    }

    public class UpdateCommentReplyDto
    {
        public string Title { get; set; }
    }
}
