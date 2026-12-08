using System.Net.Http.Json;
using Easy_Learn.UI.ViewModels.AdminVM;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>آمار تجمیعی داشبورد مدیریت.</summary>
        System.Threading.Tasks.Task<AdminDashboardVM> AdminDashboardAsync();
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<AdminDashboardVM> AdminDashboardAsync()
        {
            var result = await _httpClient.GetFromJsonAsync<AdminDashboardVM>("api/Admin/Dashboard");
            return result ?? new AdminDashboardVM();
        }
    }
}
