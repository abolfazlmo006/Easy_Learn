using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Domain.Entities;
using Easy_learn.WebApi.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Easy_Learn.WebApi.Tests;

/// <summary>
/// The unique index on CommentReactions(CommentId, UserId) means a concurrent
/// duplicate insert can now fail with a DbUpdateException. AddReaction must treat
/// that specific failure as an idempotent success, not a 500.
/// </summary>
public class CommentReactionRaceTests
{
    private const string UserId = "user-1";
    private const int CommentId = 5;

    [Fact]
    public async Task AddReaction_ConcurrentDuplicate_ReturnsSuccessWithoutThrowing()
    {
        var existing = new CommentReactionEntity
        {
            Id = 7,
            CommentId = CommentId,
            UserId = UserId,
            IsLike = true
        };

        var comments = new Mock<ICommentRepository>();
        comments.Setup(c => c.GetById(CommentId)).ReturnsAsync(new CommentEntity { Id = CommentId });

        var reactions = new Mock<ICommentReactionRepository>();
        reactions.SetupSequence(r => r.GetUserReaction(UserId, CommentId))
            .ReturnsAsync((CommentReactionEntity?)null) // pre-check: no reaction yet
            .ReturnsAsync(existing);                    // re-read after the unique-index violation

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Comment).Returns(comments.Object);
        uow.SetupGet(u => u.CommentReaction).Returns(reactions.Object);
        // The violation now surfaces at the single commit point, not inside Add.
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException(
                "An error occurred while saving the entity changes.",
                new InvalidOperationException(
                    "Cannot insert duplicate key row in object 'dbo.CommentReactions' with unique index 'IX_CommentReactions_CommentId_UserId'.")));

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(UserId);
        var service = new CommentService(uow.Object, null!, null!, currentUser.Object, TimeProvider.System);

        var response = await service.AddReaction(
            new CreateCommentReactionDto { CommentId = CommentId, IsLike = true });

        response.SuccessFul.Should().BeTrue();
        response.Message.Should().Be("لایک شد");
        reactions.Verify(r => r.Add(It.IsAny<CommentReactionEntity>()), Times.Once);
    }

    [Fact]
    public async Task AddReaction_UnrelatedDbUpdateException_Propagates()
    {
        var comments = new Mock<ICommentRepository>();
        comments.Setup(c => c.GetById(CommentId)).ReturnsAsync(new CommentEntity { Id = CommentId });

        var reactions = new Mock<ICommentReactionRepository>();
        reactions.Setup(r => r.GetUserReaction(UserId, CommentId))
            .ReturnsAsync((CommentReactionEntity?)null);

        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(u => u.Comment).Returns(comments.Object);
        uow.SetupGet(u => u.CommentReaction).Returns(reactions.Object);
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateException(
                "An error occurred while saving the entity changes.",
                new InvalidOperationException("A transport-level error has occurred when receiving results from the server.")));

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(UserId);
        var service = new CommentService(uow.Object, null!, null!, currentUser.Object, TimeProvider.System);

        var act = () => service.AddReaction(
            new CreateCommentReactionDto { CommentId = CommentId, IsLike = true });

        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
