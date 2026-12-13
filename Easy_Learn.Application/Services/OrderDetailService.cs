using Serilog;

namespace Easy_Learn.Application.Services
{
    public class OrderDetailService : IOrderDetailService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserAccountManager _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly Serilog.ILogger _logger = Log.ForContext<OrderDetailService>();

        public OrderDetailService(IUnitOfWork unitOfWork, IUserAccountManager userManager, ICurrentUser currentUser)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _currentUser = currentUser;
        }

        public async Task<Response> Add(int CourseId, string UserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            var user = await _currentUser.FindUserAsync(_userManager, UserName, cancellationToken);
            var course = await _unitOfWork.Course.GetById(CourseId, cancellationToken: cancellationToken);
            if (!course.IsFree)
            {
                var order = await _unitOfWork.Order.GetLastOrderByUser(UserName, cancellationToken: cancellationToken);
                try
                {
                    if (order == null)
                    {
                        order = await _unitOfWork.Order.Add(new OrderEntity()
                        {
                            UserId = user.Id,
                            TotalPrice = 0m,
                            IsPaid = false
                        }, cancellationToken: cancellationToken);

                        // The order line needs the generated order id, so this insert is
                        // committed first (documented split save); the rest of the use
                        // case is committed once at the end.
                        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
                    }
                    if (order.OrderDetails != null)
                    {
                        foreach (var item in order.OrderDetails)
                        {
                            if (item.CourseId == course.Id)
                            {
                                response.Message = "این دوره از قبل در سبد خرید شما وجود دارد.";
                                response.SuccessFul = false;
                                response.ErrorType = ResponseErrorType.Conflict;
                                return response;
                            }
                        }
                    }

                    var orderdetail = await _unitOfWork.OrderDetail.Add(new OrderDetailEntity()
                    {
                        Course = course,
                        OrderId = order.Id
                    }, cancellationToken: cancellationToken);

                    order.TotalPrice += orderdetail.Course.Price;
                    await _unitOfWork.Order.Update(order, cancellationToken: cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
                }
                catch (Exception x)
                {
                    _logger.Error(x, "OrderDetailService.Add failed — CourseId={CourseId}, User={UserName}", CourseId, UserName);
                    response.errors = new List<string>()
                    {
                        x.Message
                    };

                    response.Message = "افزودن دوره به سبد خرید با شکست مواجه شد";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.Unexpected;
                    return response;
                }

            }
            response.Message = "دوره به سبد خرید اضافه شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int id, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.OrderDetail.Delete(id, cancellationToken: cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }
    }
}
