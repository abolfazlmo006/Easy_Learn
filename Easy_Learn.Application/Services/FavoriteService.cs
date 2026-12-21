using Easy_Learn.Application.DTOs.CourseDto;

namespace Easy_Learn.Application.Services
{
    public class FavoriteService : IFavoriteService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        public FavoriteService(IUnitOfWork unitOfWork, IUserAccountManager userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task<Response> Add(int courseId, string userName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            if (user == null)
            {
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unauthorized;
                response.Message = "چنین کاربری پیدا نشد";
                return response;
            }
            var favorite = new FavoriteEntity { CourseId = courseId, UserId = user.Id };

            await _unitOfWork.Favorite.Add(favorite, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

            response.SuccessFul = true;
            response.Message = "عملیات با موفقیت انجام شد";
            return response;
        }

        public async Task Delete(int courseId, string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            await _unitOfWork.Favorite.Delete(user.Id, courseId, cancellationToken: cancellationToken);
        }

        public async Task<List<string>> GetByUser(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            var course_Names = await _unitOfWork.Favorite.GetByUser(user.Id, cancellationToken: cancellationToken);
            return course_Names;
        }

        public async Task<List<CourseListDto>> GetCoursesByUser(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _currentUser.FindUserAsync(_userManager, userName, cancellationToken);
            return await _unitOfWork.Favorite.GetCoursesByUser(user.Id, cancellationToken);
        }
    }
}
