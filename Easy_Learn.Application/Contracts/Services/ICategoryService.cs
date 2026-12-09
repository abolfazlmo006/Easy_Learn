using Easy_Learn.Application.DTOs.Category;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ICategoryService
    {
        Task<Response> Add(CreateCategoryDto dto);
        Task<Response> Update(UpdateCategoryDto dto , int Id);
        Task Delete(int Id);
        Task<List<GetCategoryDto>> GetAll();
    }
}
