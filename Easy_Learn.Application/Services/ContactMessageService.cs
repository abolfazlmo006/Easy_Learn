using Easy_Learn.Application.DTOs.ContactDto;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Handles public contact submissions (with silent honeypot drop and best-effort
    /// admin email notifications) and Admin inbox operations (filtering, read tracking,
    /// email replies, status updates, and soft deletion).
    /// </summary>
    public class ContactMessageService : IContactMessageService
    {
        private const string HoneypotIgnoredMarker = "ignored";

        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUser _currentUser;
        private readonly IMessageSender _messageSender;
        private readonly IAuditService _auditService;
        private readonly TimeProvider _timeProvider;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ContactMessageService> _logger;

        public ContactMessageService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICurrentUser currentUser,
            IMessageSender messageSender,
            IAuditService auditService,
            TimeProvider timeProvider,
            IConfiguration configuration,
            ILogger<ContactMessageService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUser = currentUser;
            _messageSender = messageSender;
            _auditService = auditService;
            _timeProvider = timeProvider;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<Response> SubmitAsync(CreateContactMessageDto dto, CancellationToken cancellationToken = default)
        {
            // Bots commonly fill hidden inputs; pretend it succeeded without storing or emailing.
            if (!string.IsNullOrWhiteSpace(dto.Website))
            {
                return new Response
                {
                    SuccessFul = true,
                    Message = "پیام شما با موفقیت ثبت شد. در اسرع وقت پاسخ خواهیم داد.",
                    Data = HoneypotIgnoredMarker
                };
            }

            var entity = _mapper.Map<ContactMessageEntity>(dto);
            entity.CreatedAt = _timeProvider.GetUtcNow().UtcDateTime;
            entity.Status = ContactMessageStatus.New;
            entity.UserId = _currentUser.IsAuthenticated ? _currentUser.UserId : null;

            await _unitOfWork.ContactMessage.Add(entity, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await TryNotifyAdminAsync(entity, cancellationToken);

            return new Response
            {
                SuccessFul = true,
                Message = "پیام شما با موفقیت ثبت شد. در اسرع وقت پاسخ خواهیم داد.",
                Data = entity.Id.ToString()
            };
        }

        public Task<PagedDto<ContactMessageListDto>> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            string? status,
            CancellationToken cancellationToken = default)
        {
            ContactMessageStatus? parsedStatus = null;
            if (ContactMessageStatusExtensions.TryParseFilter(status, out var filterStatus))
            {
                parsedStatus = filterStatus;
            }

            return _unitOfWork.ContactMessage.GetPagedAsync(page, pageSize, search, parsedStatus, cancellationToken);
        }

        public async Task<ContactMessageDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.ContactMessage.GetById(id, cancellationToken);
            if (entity == null)
            {
                return null;
            }

            if (entity.Status == ContactMessageStatus.New)
            {
                entity.Status = ContactMessageStatus.Read;
                entity.ReadAt = _timeProvider.GetUtcNow().UtcDateTime;
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return MapToDetail(entity);
        }

        public async Task<Response> UpdateStatusAsync(int id, ContactMessageStatus status, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.ContactMessage.GetById(id, cancellationToken);
            if (entity == null)
            {
                return NotFoundResponse();
            }

            if (status == ContactMessageStatus.Replied)
            {
                return new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Validation,
                    Message = "برای تغییر وضعیت به «پاسخ‌داده‌شده»، لطفاً از بخش ارسال پاسخ استفاده کنید."
                };
            }

            entity.Status = status;
            if (status == ContactMessageStatus.Read)
            {
                entity.ReadAt ??= _timeProvider.GetUtcNow().UtcDateTime;
            }
            else if (status == ContactMessageStatus.New)
            {
                entity.ReadAt = null;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new Response
            {
                SuccessFul = true,
                Message = status == ContactMessageStatus.Read
                    ? "وضعیت پیام به «خوانده‌شده» تغییر یافت."
                    : "وضعیت پیام به «جدید» تغییر یافت."
            };
        }

        public async Task<Response> ReplyAsync(int id, ReplyContactMessageDto dto, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.ContactMessage.GetById(id, cancellationToken);
            if (entity == null)
            {
                return NotFoundResponse();
            }

            if (!IsSmtpConfigured())
            {
                return new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Unexpected,
                    Message = "تنظیمات ارسال ایمیل (SMTP) پیکربندی نشده است."
                };
            }

            var replyText = dto.ReplyMessage.Trim();
            var html = ContactEmailTemplates.AdminReply(entity.FullName, entity.Subject, replyText);
            var emailSubject = $"پاسخ به پیام شما: {entity.Subject}";

            try
            {
                await _messageSender.SendEmailAsync(entity.Email, emailSubject, html, isMessageHtml: true, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send contact reply email for message {MessageId}", id);
                return new Response
                {
                    SuccessFul = false,
                    ErrorType = ResponseErrorType.Unexpected,
                    Message = "ارسال ایمیل پاسخ با خطا مواجه شد؛ وضعیت پیام تغییر نکرد."
                };
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var adminName = _currentUser.UserName ?? "admin";

            entity.AdminReply = replyText;
            entity.RepliedAt = now;
            entity.RepliedBy = adminName;
            entity.ReadAt ??= now;
            entity.Status = ContactMessageStatus.Replied;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _auditService.LogAsync(adminName, "Contact-Reply", $"{entity.Email} — {entity.Subject}", cancellationToken: cancellationToken);

            return new Response
            {
                SuccessFul = true,
                Message = "پاسخ با موفقیت از طریق ایمیل ارسال شد."
            };
        }

        public async Task<Response> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _unitOfWork.ContactMessage.GetById(id, cancellationToken);
            if (entity == null)
            {
                return NotFoundResponse();
            }

            await _unitOfWork.ContactMessage.Delete(id, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var adminName = _currentUser.UserName ?? "admin";
            await _auditService.LogAsync(adminName, "Contact-Delete", $"{entity.Email} — {entity.Subject}", cancellationToken: cancellationToken);

            return new Response
            {
                SuccessFul = true,
                Message = "پیام تماس حذف شد."
            };
        }

        private async Task TryNotifyAdminAsync(ContactMessageEntity entity, CancellationToken cancellationToken)
        {
            if (!IsSmtpConfigured())
            {
                return;
            }

            var notifyEmail = ResolveAdminNotifyEmail();
            if (string.IsNullOrWhiteSpace(notifyEmail))
            {
                return;
            }

            try
            {
                var html = ContactEmailTemplates.AdminNotification(entity);
                await _messageSender.SendEmailAsync(
                    notifyEmail,
                    $"پیام تماس جدید: {entity.Subject}",
                    html,
                    isMessageHtml: true,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // Email failure must never lose or reject a persisted contact submission.
                _logger.LogWarning(ex, "Failed to send admin notification email for contact message {MessageId}", entity.Id);
            }
        }

        private bool IsSmtpConfigured()
            => !string.IsNullOrWhiteSpace(_configuration["EmailSetting:Host"]);

        private string? ResolveAdminNotifyEmail()
        {
            var candidates = new[]
            {
                _configuration["Contact:NotifyEmail"],
                _configuration["SeedData:AdminEmail"],
                _configuration["EmailSetting:Email_Complete"]
            };

            return candidates.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e));
        }

        private static Response NotFoundResponse() => new()
        {
            SuccessFul = false,
            ErrorType = ResponseErrorType.NotFound,
            Message = "پیام تماس مورد نظر یافت نشد."
        };

        private static ContactMessageDetailDto MapToDetail(ContactMessageEntity entity) => new()
        {
            Id = entity.Id,
            FullName = entity.FullName,
            Email = entity.Email,
            Phone = entity.Phone,
            Subject = entity.Subject,
            Message = entity.Message,
            UserId = entity.UserId,
            Status = entity.Status.ToString(),
            CreatedAt = entity.CreatedAt,
            ReadAt = entity.ReadAt,
            AdminReply = entity.AdminReply,
            RepliedAt = entity.RepliedAt,
            RepliedBy = entity.RepliedBy
        };
    }
}
