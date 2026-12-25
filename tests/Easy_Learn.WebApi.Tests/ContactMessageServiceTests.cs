using AutoMapper;
using Easy_Learn.Application.Common;
using Easy_Learn.Application.Contracts;
using Easy_Learn.Application.Contracts.Repositories;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.ContactDto;
using Easy_Learn.Application.Mapping_Profile;
using Easy_Learn.Application.Services;
using Easy_Learn.Domain.Entities;
using Easy_Learn.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Easy_Learn.WebApi.Tests;

public class ContactMessageServiceTests
{
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }

    private static IMapper CreateMapper()
        => new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static IConfiguration CreateConfig(Dictionary<string, string?> values)
        => new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static Dictionary<string, string?> ConfiguredSmtp(string? notifyEmail = "admin@easylearn.test") => new()
    {
        ["EmailSetting:Host"] = "smtp.test.local",
        ["EmailSetting:Port"] = "587",
        ["EmailSetting:Email"] = "noreply",
        ["EmailSetting:Email_Complete"] = "noreply@easylearn.test",
        ["EmailSetting:Password"] = "secret",
        ["Contact:NotifyEmail"] = notifyEmail
    };

    private static (ContactMessageService Service, Mock<IUnitOfWork> Uow, Mock<IContactMessageRepository> Repo, Mock<IMessageSender> Sender, Mock<IAuditService> Audit, Mock<ICurrentUser> User)
        CreateSut(IConfiguration config, DateTimeOffset? now = null, bool isAuthenticated = false, string? userId = null, string? userName = "admin")
    {
        var uow = new Mock<IUnitOfWork>();
        var repo = new Mock<IContactMessageRepository>();
        var sender = new Mock<IMessageSender>();
        var audit = new Mock<IAuditService>();
        var currentUser = new Mock<ICurrentUser>();

        uow.SetupGet(u => u.ContactMessage).Returns(repo.Object);
        currentUser.SetupGet(u => u.IsAuthenticated).Returns(isAuthenticated);
        currentUser.SetupGet(u => u.UserId).Returns(userId);
        currentUser.SetupGet(u => u.UserName).Returns(userName);

        var service = new ContactMessageService(
            uow.Object,
            CreateMapper(),
            currentUser.Object,
            sender.Object,
            audit.Object,
            new FixedTimeProvider(now ?? new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero)),
            config,
            NullLogger<ContactMessageService>.Instance);

        return (service, uow, repo, sender, audit, currentUser);
    }

    [Fact]
    public async Task SubmitAsync_ValidInput_PersistsUtcEntityAndSendsHtmlEncodedAdminNotification()
    {
        var now = new DateTimeOffset(2026, 12, 25, 10, 30, 0, TimeSpan.Zero);
        var (service, uow, repo, sender, _, _) = CreateSut(
            CreateConfig(ConfiguredSmtp("support@easylearn.test")),
            now: now,
            isAuthenticated: true,
            userId: "user-42");

        ContactMessageEntity? saved = null;
        repo.Setup(r => r.Add(It.IsAny<ContactMessageEntity>(), It.IsAny<CancellationToken>()))
            .Callback<ContactMessageEntity, CancellationToken>((e, _) =>
            {
                e.Id = 7;
                saved = e;
            })
            .ReturnsAsync((ContactMessageEntity e, CancellationToken _) => e);

        string? capturedHtml = null;
        sender.Setup(s => s.SendEmailAsync("support@easylearn.test", It.IsAny<string>(), It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .Callback<string, string, string, bool, CancellationToken>((_, _, html, _, _) => capturedHtml = html)
            .Returns(Task.CompletedTask);

        var result = await service.SubmitAsync(new CreateContactMessageDto
        {
            FullName = "<script>alert(1)</script>",
            Email = "visitor@example.com",
            Phone = "09121234567",
            Subject = "<b>Help</b>",
            Message = "Hello <img src=x onerror=alert(1)>"
        });

        result.SuccessFul.Should().BeTrue();
        result.Data.Should().Be("7");
        saved.Should().NotBeNull();
        saved!.CreatedAt.Should().Be(now.UtcDateTime);
        saved.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        saved.Status.Should().Be(ContactMessageStatus.New);
        saved.UserId.Should().Be("user-42");

        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        sender.Verify(s => s.SendEmailAsync("support@easylearn.test", It.IsAny<string>(), It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
        capturedHtml.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;");
        capturedHtml.Should().Contain("&lt;b&gt;Help&lt;/b&gt;");
        capturedHtml.Should().NotContain("<script>");
    }

    [Fact]
    public async Task SubmitAsync_HoneypotFilled_ReturnsSuccessWithoutPersistingOrSendingEmail()
    {
        var (service, uow, repo, sender, _, _) = CreateSut(CreateConfig(ConfiguredSmtp()));

        var result = await service.SubmitAsync(new CreateContactMessageDto
        {
            FullName = "Spam Bot",
            Email = "bot@spam.example",
            Subject = "Buy now",
            Message = "This is automated spam content.",
            Website = "https://spam.example"
        });

        result.SuccessFul.Should().BeTrue();
        result.Data.Should().Be("ignored");
        repo.Verify(r => r.Add(It.IsAny<ContactMessageEntity>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        sender.Verify(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SubmitAsync_WhenSmtpThrows_StillPersistsAndReturnsSuccess()
    {
        var (service, uow, repo, sender, _, _) = CreateSut(CreateConfig(ConfiguredSmtp()));
        repo.Setup(r => r.Add(It.IsAny<ContactMessageEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContactMessageEntity e, CancellationToken _) => e);
        sender.Setup(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP down"));

        var result = await service.SubmitAsync(new CreateContactMessageDto
        {
            FullName = "Sara",
            Email = "sara@example.com",
            Subject = "Support",
            Message = "I need help with my course access."
        });

        result.SuccessFul.Should().BeTrue();
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMessageIsNew_MarksAsReadWithUtcTimestamp()
    {
        var now = new DateTimeOffset(2026, 12, 25, 11, 0, 0, TimeSpan.Zero);
        var (service, uow, repo, _, _, _) = CreateSut(CreateConfig(new()), now: now);

        var entity = new ContactMessageEntity
        {
            Id = 5,
            FullName = "Ali",
            Email = "ali@example.com",
            Subject = "Hello",
            Message = "Test message body.",
            Status = ContactMessageStatus.New,
            CreatedAt = now.AddHours(-1).UtcDateTime
        };
        repo.Setup(r => r.GetById(5, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var detail = await service.GetByIdAsync(5);

        detail.Should().NotBeNull();
        detail!.Status.Should().Be("Read");
        detail.ReadAt.Should().Be(now.UtcDateTime);
        entity.Status.Should().Be(ContactMessageStatus.Read);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenAlreadyRead_DoesNotOverwriteReadAtOrSave()
    {
        var existingReadAt = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
        var (service, uow, repo, _, _, _) = CreateSut(CreateConfig(new()));

        var entity = new ContactMessageEntity
        {
            Id = 6,
            FullName = "Ali",
            Email = "ali@example.com",
            Subject = "Hello",
            Message = "Test message body.",
            Status = ContactMessageStatus.Read,
            ReadAt = existingReadAt
        };
        repo.Setup(r => r.GetById(6, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        var detail = await service.GetByIdAsync(6);

        detail!.ReadAt.Should().Be(existingReadAt);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReplyAsync_ValidReply_SendsEncodedEmailUpdatesEntityAndLogsAudit()
    {
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        var (service, uow, repo, sender, audit, _) = CreateSut(
            CreateConfig(ConfiguredSmtp()),
            now: now,
            isAuthenticated: true,
            userName: "superadmin");

        var entity = new ContactMessageEntity
        {
            Id = 9,
            FullName = "Sara",
            Email = "sara@example.com",
            Subject = "Question",
            Message = "Original message",
            Status = ContactMessageStatus.Read
        };
        repo.Setup(r => r.GetById(9, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

        string? capturedHtml = null;
        sender.Setup(s => s.SendEmailAsync("sara@example.com", It.IsAny<string>(), It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .Callback<string, string, string, bool, CancellationToken>((_, _, html, _, _) => capturedHtml = html)
            .Returns(Task.CompletedTask);

        var result = await service.ReplyAsync(9, new ReplyContactMessageDto
        {
            ReplyMessage = "Here is your answer <b>now</b>"
        });

        result.SuccessFul.Should().BeTrue();
        entity.Status.Should().Be(ContactMessageStatus.Replied);
        entity.AdminReply.Should().Be("Here is your answer <b>now</b>");
        entity.RepliedAt.Should().Be(now.UtcDateTime);
        entity.RepliedBy.Should().Be("superadmin");
        entity.ReadAt.Should().Be(now.UtcDateTime);
        capturedHtml.Should().Contain("&lt;b&gt;now&lt;/b&gt;");
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(a => a.LogAsync("superadmin", "Contact-Reply", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReplyAsync_WhenSmtpUnconfiguredOrFails_ReturnsUnexpectedWithoutMarkingReplied()
    {
        // Unconfigured SMTP
        var (unconfService, unconfUow, unconfRepo, unconfSender, _, _) = CreateSut(CreateConfig(new()));
        var entity1 = new ContactMessageEntity { Id = 1, Email = "a@b.com", Subject = "S", Status = ContactMessageStatus.Read };
        unconfRepo.Setup(r => r.GetById(1, It.IsAny<CancellationToken>())).ReturnsAsync(entity1);

        var unconfResult = await unconfService.ReplyAsync(1, new ReplyContactMessageDto { ReplyMessage = "Answer text" });
        unconfResult.SuccessFul.Should().BeFalse();
        unconfResult.ErrorType.Should().Be(ResponseErrorType.Unexpected);
        entity1.Status.Should().Be(ContactMessageStatus.Read);
        entity1.AdminReply.Should().BeNull();
        unconfSender.Verify(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        unconfUow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

        // Failing SMTP
        var (failService, failUow, failRepo, failSender, _, _) = CreateSut(CreateConfig(ConfiguredSmtp()));
        var entity2 = new ContactMessageEntity { Id = 2, Email = "a@b.com", Subject = "S", Status = ContactMessageStatus.Read };
        failRepo.Setup(r => r.GetById(2, It.IsAny<CancellationToken>())).ReturnsAsync(entity2);
        failSender.Setup(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP timeout"));

        var failResult = await failService.ReplyAsync(2, new ReplyContactMessageDto { ReplyMessage = "Answer text" });
        failResult.SuccessFul.Should().BeFalse();
        failResult.ErrorType.Should().Be(ResponseErrorType.Unexpected);
        entity2.Status.Should().Be(ContactMessageStatus.Read);
        entity2.AdminReply.Should().BeNull();
        failUow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ExistingAndMissing_BehavesCorrectly()
    {
        var (service, uow, repo, _, audit, _) = CreateSut(CreateConfig(new()), isAuthenticated: true, userName: "admin1");
        repo.Setup(r => r.GetById(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactMessageEntity { Id = 10, Email = "x@y.com", Subject = "Sub" });
        repo.Setup(r => r.GetById(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ContactMessageEntity)null!);

        var deleted = await service.DeleteAsync(10);
        deleted.SuccessFul.Should().BeTrue();
        repo.Verify(r => r.Delete(10, It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(a => a.LogAsync("admin1", "Contact-Delete", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);

        var missing = await service.DeleteAsync(99);
        missing.SuccessFul.Should().BeFalse();
        missing.ErrorType.Should().Be(ResponseErrorType.NotFound);
    }

    [Fact]
    public async Task UpdateStatusAsync_RejectsSettingRepliedDirectly()
    {
        var (service, uow, repo, _, _, _) = CreateSut(CreateConfig(new()));
        repo.Setup(r => r.GetById(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContactMessageEntity { Id = 3, Status = ContactMessageStatus.New });

        var res = await service.UpdateStatusAsync(3, ContactMessageStatus.Replied);
        res.SuccessFul.Should().BeFalse();
        res.ErrorType.Should().Be(ResponseErrorType.Validation);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
