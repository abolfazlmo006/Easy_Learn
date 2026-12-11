using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IOrderService
    {
        Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId , string UserName, CancellationToken cancellationToken = default);
        Task<PagedDto<GetOrderListDto>> GetOrdersByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<Response> Buy(string UserName, CancellationToken cancellationToken = default);
        Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName, CancellationToken cancellationToken = default);
    }
}
