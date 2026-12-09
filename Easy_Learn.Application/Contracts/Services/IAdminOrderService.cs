using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IAdminOrderService
    {
        Task<PagedDto<AdminOrderListDto>> GetPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate);

        Task<AdminOrderDetailDto> GetById(int id);

        Task<string> ExportCsv(string search, string status, DateTime? fromDate, DateTime? toDate);
    }
}
