using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Course moderation for the admin panel.
    /// </summary>
    public class AdminCourseService : IAdminCourseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;
        private readonly TimeProvider _timeProvider;

        public AdminCourseService(IUnitOfWork unitOfWork, IAuditService auditService, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
            _timeProvider = timeProvider;
        }

        public Task<PagedDto<AdminCourseListDto>> GetPaged(int page, int pageSize, string search, string status, CancellationToken cancellationToken = default)
            => _unitOfWork.Course.GetPagedForAdmin(page, pageSize, search, status, cancellationToken: cancellationToken);

        public async Task<Response> Reject(int id, string reason, string adminUserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var course = await _unitOfWork.Course.GetById(id, cancellationToken: cancellationToken);
            if (course == null)
            {
                response.Message = "دوره‌ای با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            course.Status = CourseStatus.Rejected;
            course.RejectReason = reason;
            course.UpdateTime = _timeProvider.GetUtcNow().UtcDateTime;
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            await _auditService.LogAsync(adminUserName, "Course-Reject", $"{course.Name}: {reason}", cancellationToken: cancellationToken);

            response.Message = $"دوره {course.Name} رد شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
