using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_learn.WebApi.Services
{
    /// <summary>
    /// Course moderation for the admin panel.
    /// </summary>
    public class AdminCourseService : IAdminCourseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAuditService _auditService;

        public AdminCourseService(IUnitOfWork unitOfWork, IAuditService auditService)
        {
            _unitOfWork = unitOfWork;
            _auditService = auditService;
        }

        public Task<PagedDto<AdminCourseListDto>> GetPaged(int page, int pageSize, string search, string status)
            => _unitOfWork.Course.GetPagedForAdmin(page, pageSize, search, status);

        public async Task<Response> Reject(int id, string reason, string adminUserName)
        {
            var response = new Response();
            var course = await _unitOfWork.Course.GetById(id);
            if (course == null)
            {
                response.Message = "دوره‌ای با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            course.Status = CourseStatus.Rejected;
            course.RejectReason = reason;
            course.UpdateTime = DateTime.Now;
            await _unitOfWork.SaveChangesAsync();

            await _auditService.LogAsync(adminUserName, "Course-Reject", $"{course.Name}: {reason}");

            response.Message = $"دوره {course.Name} رد شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
