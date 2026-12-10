using System.Text;
using Easy_Learn.Application.Contracts.Services;
using Easy_Learn.Application.DTOs.AdminDto;
using Easy_Learn.Application.Common;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Order reporting for the admin panel.
    /// </summary>
    public class AdminOrderService : IAdminOrderService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AdminOrderService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task<PagedDto<AdminOrderListDto>> GetPaged(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
            => _unitOfWork.Order.GetAdminPaged(page, pageSize, search, status, fromDate, toDate, cancellationToken: cancellationToken);

        public Task<AdminOrderDetailDto> GetById(int id, CancellationToken cancellationToken = default)
            => _unitOfWork.Order.GetAdminDetail(id, cancellationToken: cancellationToken);

        public async Task<string> ExportCsv(string search, string status, DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
        {
            var rows = await _unitOfWork.Order.GetAdminList(search, status, fromDate, toDate, cancellationToken: cancellationToken);

            var sb = new StringBuilder();
            sb.AppendLine("Id,UserName,FullName,ItemCount,TotalPrice,BuyTime,Status");
            foreach (var r in rows)
            {
                sb.Append(r.Id).Append(',')
                  .Append(CsvField(r.UserName)).Append(',')
                  .Append(CsvField(r.FullName)).Append(',')
                  .Append(r.ItemCount).Append(',')
                  .Append(r.TotalPrice).Append(',')
                  .Append(r.BuyTime?.ToString("yyyy-MM-dd HH:mm") ?? "").Append(',')
                  .AppendLine(r.IsPaid ? "Paid" : "Pending");
            }

            return sb.ToString();
        }

        private static string CsvField(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            return value;
        }
    }
}
