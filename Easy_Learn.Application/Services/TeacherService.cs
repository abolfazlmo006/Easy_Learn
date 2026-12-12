using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Services
{
    public class TeacherService : ITeacherService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        public TeacherService(IUnitOfWork unitOfWork, IMapper mapper, IUserAccountManager userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.Teacher.Delete(Id, cancellationToken: cancellationToken);
        }

        public async Task<List<GetRequestForTeacherDto>> GetRequestForTeacher(CancellationToken cancellationToken = default)
        {
            var requests = await _unitOfWork.Teacher.GetRequestForTeacher(cancellationToken: cancellationToken);
            return requests;
        }

        public async Task<Response> RequestForTeacher(RequestForTeacherDto dto ,string UseName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, UseName, cancellationToken);
            if (user == null)
            {
                response.Message = "کاربری با این مشخصات یافت نشد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            // Only a plain user (exactly one role) may apply to become a teacher;
            // admins and existing teachers are rejected here instead of in the controller.
            var roles = await _userManager.GetRolesAsync(user, cancellationToken);
            if (roles.Count != 1)
            {
                response.Message = "شما مجاز به ثبت درخواست تدریس نیستید";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Forbidden;
                return response;
            }

            var map = _mapper.Map<RequestForTeacherEntity>(dto);
            map.UserId = user.Id;
            await _unitOfWork.Teacher.RequestForTeacher(map, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);


            response.Message = "عملیات درخواست با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task VerifyRequestForTeacher(int RequestForTeacher_Id, CancellationToken cancellationToken = default)
        {
            var result = await _unitOfWork.Teacher.VerifyRequestForTeacher(RequestForTeacher_Id, cancellationToken: cancellationToken);
            if (result == null)
            {
                return;
            }

            // Commit the request approval and the teacher profile before touching Identity.
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            var user = await _userManager.FindByIdAsync(result, cancellationToken);
            if (user != null && !await _userManager.IsInRoleAsync(user, "Teacher", cancellationToken))
            {
                await _userManager.AddToRoleAsync(user, "Teacher", cancellationToken);
            }
        }

        public async Task<Response> RejectRequestForTeacher(int RequestForTeacher_Id, string reason, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var result = await _unitOfWork.Teacher.RejectRequestForTeacher(RequestForTeacher_Id, reason, cancellationToken: cancellationToken);
            if (!result)
            {
                response.Message = "درخواست یافت نشد یا قبلاً تایید شده است";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.NotFound;
                return response;
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            response.Message = "درخواست تدریس رد شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
