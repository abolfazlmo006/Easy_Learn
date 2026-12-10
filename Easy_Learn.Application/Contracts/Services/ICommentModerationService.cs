namespace Easy_Learn.Application.Contracts.Services
{
    /// <summary>Moderation (approval) of comments.</summary>
    public interface ICommentModerationService
    {
        Task<Response> Verify(int CommentId, CancellationToken cancellationToken = default);
    }
}
