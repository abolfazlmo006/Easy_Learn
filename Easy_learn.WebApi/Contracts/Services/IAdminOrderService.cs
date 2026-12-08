using Easy_learn.WebApi.DTOs.AdminDto;
using Easy_learn.WebApi.Services.Base;

namespace Easy_learn.WebApi.Contracts.Services
{
    public interface IAdminOrderService
    {
        Task<PagedDto<AdminOrderListDto>> GetPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate);

        Task<AdminOrderDetailDto> GetById(int id);

        Task<string> ExportCsv(string search, string status, DateTime? fromDate, DateTime? toDate);
    }
}
