using Easy_Learn.Application.Common;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.DTOs.Order_OrderDetail_Dto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IOrderRepository : IGenericRepository<OrderEntity>
    {
        Task<PagedDto<AdminOrderListDto>> GetAdminPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
        Task<List<AdminOrderListDto>> GetAdminList(
            string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
        Task<AdminOrderDetailDto> GetAdminDetail(int id, CancellationToken cancellationToken = default);
        Task<PagedDto<GetOrderListDto>> GetOrdersByUser(string UserName, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
        Task<List<GetOrderDetailDto>> GetOrderByUserWithDetail(int OrderId , string UserName, CancellationToken cancellationToken = default);
        Task<OrderEntity> GetLastOrderByUser(string UserName, CancellationToken cancellationToken = default);
        Task<OrderEntity> Buy(string UserName, CancellationToken cancellationToken = default);
        Task<GetOrderDetailDto> GetLastOrderByUserWithIncloude(string UserName, CancellationToken cancellationToken = default);
    }
}
