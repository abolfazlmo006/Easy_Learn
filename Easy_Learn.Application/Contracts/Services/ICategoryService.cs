using Easy_Learn.Application.DTOs.Category;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ICategoryService
    {
        Task<Response> Add(CreateCategoryDto dto, CancellationToken cancellationToken = default);
        Task<Response> Update(UpdateCategoryDto dto , int Id, CancellationToken cancellationToken = default);
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<List<GetCategoryDto>> GetAll(CancellationToken cancellationToken = default);
    }
}
