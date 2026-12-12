namespace Easy_Learn.Application.DTOs.CommentDto
{
    public class CommentReactionDto
    {
        public int Id { get; set; }
        public int CommentId { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public bool IsLike { get; set; }
        public DateTime CreateTime { get; set; }
        public int LikeCount { get; set; }
        public int DislikeCount { get; set; }
    }

    public class CreateCommentReactionDto
    {
        public int CommentId { get; set; }
        public bool IsLike { get; set; }
    }
}
