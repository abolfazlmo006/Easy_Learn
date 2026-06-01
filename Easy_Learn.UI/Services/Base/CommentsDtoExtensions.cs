#nullable enable

namespace Easy_Learn.UI.Services.Base
{
    public partial class CommentsDto
    {
        public int LikeCount { get; set; }
        public int DislikeCount { get; set; }
        public int ReplyCount { get; set; }
        public System.Collections.Generic.ICollection<CommentReplyDto>? Replies { get; set; }
        public bool? UserReaction { get; set; }
    }
}
