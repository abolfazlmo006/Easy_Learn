using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>Paged and filtered order list.</summary>
        System.Threading.Tasks.Task<PagedVM<AdminOrderListVM>> AdminOrdersAsync(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate);

        /// <summary>Details of a single order.</summary>
        System.Threading.Tasks.Task<AdminOrderDetailVM> AdminOrderAsync(int id);

        /// <summary>Order report as CSV with the same filters.</summary>
        System.Threading.Tasks.Task<string> AdminOrdersExportAsync(string search, string status, DateTime? fromDate, DateTime? toDate);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<PagedVM<AdminOrderListVM>> AdminOrdersAsync(
            int page, int pageSize, string search, string status, DateTime? fromDate, DateTime? toDate)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
            if (fromDate.HasValue) qs.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue) qs.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            var result = await _httpClient.GetFromJsonAsync<PagedVM<AdminOrderListVM>>(
                $"api/Admin/Orders?{string.Join("&", qs)}");

            return result ?? new PagedVM<AdminOrderListVM>();
        }

        public virtual async System.Threading.Tasks.Task<AdminOrderDetailVM> AdminOrderAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<AdminOrderDetailVM>($"api/Admin/Order/{id}");
        }

        public virtual async System.Threading.Tasks.Task<string> AdminOrdersExportAsync(
            string search, string status, DateTime? fromDate, DateTime? toDate)
        {
            var qs = new List<string>();
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
            if (fromDate.HasValue) qs.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
            if (toDate.HasValue) qs.Add($"toDate={toDate.Value:yyyy-MM-dd}");

            return await _httpClient.GetStringAsync($"api/Admin/Orders/Export?{string.Join("&", qs)}");
        }
    }
}
