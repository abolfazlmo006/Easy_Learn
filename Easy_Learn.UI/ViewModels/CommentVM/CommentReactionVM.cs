namespace Easy_Learn.UI.ViewModels.CommentVM
{
    public class CommentReactionVM
    {
        public int Id { get; set; }
        public int CommentId { get; set; }
        public bool IsLike { get; set; }
    }

    public class CreateCommentReactionVM
    {
        public int CommentId { get; set; }
        public bool IsLike { get; set; }
    }
}
