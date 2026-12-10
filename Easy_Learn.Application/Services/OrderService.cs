using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;
using Serilog;

namespace Easy_Learn.Application.Services
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICourseService _courseService;
        private readonly Serilog.ILogger _logger = Log.ForContext<OrderService>();

        public OrderService(IUnitOfWork unitOfWork, ICourseService courseService)
        {
            _unitOfWork = unitOfWork;
            _courseService = courseService;
        }

        public async Task<Response> Buy(string UserName, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            try
            {
                var order = await _unitOfWork.Order.Buy(UserName, cancellationToken: cancellationToken);
                var courseIds = await _unitOfWork.OrderDetail.GetCourseId(order.Id, cancellationToken: cancellationToken);
                foreach (var courseId in courseIds)
                {
                    await _courseService.Buy(courseId, UserName, cancellationToken: cancellationToken);
                }
                // Also covers the case with no order lines, where nothing above committed
                // the paid state of the order.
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

        public async Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetLastOrderByUserWithIncloude(UserName, cancellationToken: cancellationToken);
        }

        public async Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId, string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetOrderByUserWithDetail(OrderId, UserName, cancellationToken: cancellationToken);
        }

        public async Task<List<GetOrderListDto>> GetOrdersByUser(string UserName, CancellationToken cancellationToken = default)
        {
            return await _unitOfWork.Order.GetOrdersByUser(UserName, cancellationToken: cancellationToken);
        }
    }
}
