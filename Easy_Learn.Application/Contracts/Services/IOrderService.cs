using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IOrderService
    {
        Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId , string UserName);
        Task<List<GetOrderListDto>> GetOrdersByUser(string UserName);
        Task<Response> Buy(string UserName);
        Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName);
    }
}
