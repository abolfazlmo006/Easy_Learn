using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;
using Serilog;

namespace Easy_Learn.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly Serilog.ILogger _logger = Log.ForContext<OrderService>();

        public OrderService(IUnitOfWork unitOfWork, IUserAccountManager userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task<Response> Buy(string UserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            try
            {
                var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
                if (user == null)
                {
                    return Fail(response, "کاربر یافت نشد", ResponseErrorType.Unauthorized);
                }

                var order = await _unitOfWork.Order.GetLastOrderByUser(UserName, cancellationToken: cancellationToken);
                if (order == null)
                {
                    return Fail(response, "سفارشی برای پرداخت یافت نشد", ResponseErrorType.NotFound);
                }

                var courseIds = (await _unitOfWork.OrderDetail.GetCourseId(order.Id, cancellationToken: cancellationToken))
                    .Distinct()
                    .ToList();

                // Validate the whole order before staging anything: one invalid line must
                // leave the order unpaid and no enrollment behind.
                foreach (var courseId in courseIds)
                {
                    var course = await _unitOfWork.Course.GetById(courseId, cancellationToken: cancellationToken);
                    if (course == null)
                    {
                        return Fail(response, "دوره یافت نشد", ResponseErrorType.NotFound);
                    }

                    if (await _unitOfWork.User.IsStudent(user.Id, courseId, cancellationToken: cancellationToken))
                    {
                        return Fail(response, "شما قبلاً این دوره را خریداری کرده‌اید", ResponseErrorType.Conflict);
                    }
                }

                // Stage every write, then commit once: EF wraps the order update and all
                // enrollment inserts in a single transaction, so a failure rolls back all.
                // Also covers the case with no order lines, where only the paid state changes.
                await _unitOfWork.Order.Buy(UserName, cancellationToken: cancellationToken);
                await _unitOfWork.CourseEntityUserEntity.AddRange(
                    courseIds.Select(courseId => new CourseEntityUserEntity
                    {
                        CourseId = courseId,
                        UserId = user.Id
                    }),
                    cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            }
            catch (Exception x)
            {
                // Buying is the most important operation - the full error is recorded
                _logger.Error(x, "OrderService.Buy failed for {UserName}", UserName);
                response.errors = new List<string>()
                {
                    x.Message
                };
                response.Message = "عملیات با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unexpected;
                return response;
            }

            response.SuccessFul = true;
            response.Message = "عملیات با موفقیت انجام شد";

            return response;
        }

        private static Response Fail(Response response, string message, ResponseErrorType errorType)
        {
            response.Message = message;
            response.SuccessFul = false;
            response.ErrorType = errorType;
            return response;
        }

        public async Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetLastOrderByUserWithIncloude(UserName, cancellationToken: cancellationToken);
        }

        public async Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId, string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetOrderByUserWithDetail(OrderId, UserName, cancellationToken: cancellationToken);
        }

        public async Task<PagedDto<GetOrderListDto>> GetOrdersByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetOrdersByUser(UserName, page, pageSize, cancellationToken: cancellationToken);
        }
    }
}
