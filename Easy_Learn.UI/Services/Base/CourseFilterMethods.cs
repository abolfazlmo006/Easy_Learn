using Easy_Learn.UI.Services.Base;
using Easy_Learn.UI.ViewModels.CourseVM;
using System.Net.Http.Json;

namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        System.Threading.Tasks.Task<PagedVM<CourseListVM>> CourseFilteredAsync(
            int page, int pageSize, string search, int? categoryId, string level, string priceType, string sort);
    }

    public partial class Client : IClient
    {
        /// <returns>Success</returns>
        /// <exception cref="ApiException">A server side error occurred.</exception>
        public virtual async System.Threading.Tasks.Task<PagedVM<CourseListVM>> CourseFilteredAsync(
            int page, int pageSize, string search, int? categoryId, string level, string priceType, string sort)
        {
            var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
            if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search)}");
            if (categoryId.HasValue && categoryId.Value > 0) qs.Add($"categoryId={categoryId.Value}");
            if (!string.IsNullOrWhiteSpace(level)) qs.Add($"level={Uri.EscapeDataString(level)}");
            if (!string.IsNullOrWhiteSpace(priceType)) qs.Add($"priceType={Uri.EscapeDataString(priceType)}");
            if (!string.IsNullOrWhiteSpace(sort)) qs.Add($"sort={Uri.EscapeDataString(sort)}");

            var raw = await _httpClient.GetFromJsonAsync<PagedVM<CourseListDto>>(
                $"api/Course/Filtered?{string.Join("&", qs)}");

            // نگاشت DTO → VM همین‌جا انجام می‌شود (سبک سبک‌وزن، بدون AutoMapper برای این مورد خاص)
            return new PagedVM<CourseListVM>
            {
                Items = raw?.Items?.Select(d => new CourseListVM
                {
                    Id = d.Id,
                    Name = d.Name,
                    Short_Description = d.Short_Description,
                    Teacher_Name = d.Teacher_Name,
                    Status = d.Status,
                    Price = d.Price,
                    Length_Course = d.Length_Course,
                    IsFree = d.IsFree,
                    IsSuccess = d.IsSuccess,
                    Image = d.Image
                }).ToList() ?? new List<CourseListVM>(),
                Page = raw?.Page ?? 1,
                PageSize = raw?.PageSize ?? pageSize,
                TotalCount = raw?.TotalCount ?? 0
            };
        }
    }
}
