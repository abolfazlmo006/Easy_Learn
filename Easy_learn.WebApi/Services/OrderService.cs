using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;
using Serilog;

namespace Easy_learn.WebApi.Services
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

        public async Task<Response> Buy(string UserName)
        {
            var response = new Response();
            try
            {
                var order = await _unitOfWork.Order.Buy(UserName);
                var courseIds = await _unitOfWork.OrderDetail.GetCourseId(order.Id);
                foreach (var courseId in courseIds)
                {
                    await _courseService.Buy(courseId, UserName);
                }
                // Also covers the case with no order lines, where nothing above committed
                // the paid state of the order.
                await _unitOfWork.SaveChangesAsync();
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

        public async Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName)
        {
            return await _unitOfWork.Order.GetLastOrderByUserWithIncloude(UserName);
        }

        public async Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId, string UserName)
        {
            return await _unitOfWork.Order.GetOrderByUserWithDetail(OrderId, UserName);
        }

        public async Task<List<GetOrderListDto>> GetOrdersByUser(string UserName)
        {
            return await _unitOfWork.Order.GetOrdersByUser(UserName);
        }
    }
}
