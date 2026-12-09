namespace Easy_Learn.Application.Contracts.Services
{
    public interface IOrderDetailService
    {
        Task Delete(int id);
        Task<Response> Add(int CourseId , string UserName);
    }
}
