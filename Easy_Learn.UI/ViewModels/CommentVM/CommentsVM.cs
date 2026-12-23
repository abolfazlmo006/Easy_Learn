namespace Easy_Learn.UI.ViewModels.CommentVM
{
    public class CommentsVM
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string Full_Name { get; set; }
        public bool Private { get; set; }
        public bool IsSuccess { get; set; }
        public string Title { get; set; }
        public DateTime DateTime { get; set; }
        public string UserName { get; set; }
        public int LikeCount { get; set; }
        public int DislikeCount { get; set; }
        public int ReplyCount { get; set; }
        public List<CommentReplyVM>? Replies { get; set; }
        public bool? UserReaction { get; set; } // null = no reaction, true = like, false = dislike
        public bool IsDeleted { get; set; }
        public bool IsCourseAvailable { get; set; }
    }
}
