#nullable enable

namespace Easy_Learn.UI.Services.Base
{
    [System.CodeDom.Compiler.GeneratedCode("NSwag", "14.0.7.0 (NJsonSchema v11.0.0.0 (Newtonsoft.Json v13.0.0.0))")]
    public partial class CreateCommentReplyDto
    {
        public string Title { get; set; } = default!;
        public int CommentId { get; set; }
    }

    [System.CodeDom.Compiler.GeneratedCode("NSwag", "14.0.7.0 (NJsonSchema v11.0.0.0 (Newtonsoft.Json v13.0.0.0))")]
    public partial class CreateCommentReactionDto
    {
        public int CommentId { get; set; }
        public bool IsLike { get; set; }
    }

    [System.CodeDom.Compiler.GeneratedCode("NSwag", "14.0.7.0 (NJsonSchema v11.0.0.0 (Newtonsoft.Json v13.0.0.0))")]
    public partial class CommentReplyDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = default!;
        public string Full_Name { get; set; } = default!;
        public string UserName { get; set; } = default!;
        public System.DateTime DateTime { get; set; }
        public int CommentId { get; set; }
    }

    [System.CodeDom.Compiler.GeneratedCode("NSwag", "14.0.7.0 (NJsonSchema v11.0.0.0 (Newtonsoft.Json v13.0.0.0))")]
    public partial class CommentReactionDto
    {
        public int Id { get; set; }
        public int CommentId { get; set; }
        public string UserId { get; set; } = default!;
        public string UserName { get; set; } = default!;
        public bool IsLike { get; set; }
        public System.DateTime CreateTime { get; set; }
        public int LikeCount { get; set; }
        public int DislikeCount { get; set; }
    }

    [System.CodeDom.Compiler.GeneratedCode("NSwag", "14.0.7.0 (NJsonSchema v11.0.0.0 (Newtonsoft.Json v13.0.0.0))")]
    public partial class UpdateCommentReplyDto
    {
        public string Title { get; set; } = default!;
    }
}
