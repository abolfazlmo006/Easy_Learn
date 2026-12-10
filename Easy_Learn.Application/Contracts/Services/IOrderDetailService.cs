namespace Easy_Learn.Application.Contracts.Services
{
    public interface IOrderDetailService
    {
        Task Delete(int id, CancellationToken cancellationToken = default);
        Task<Response> Add(int CourseId , string UserName, CancellationToken cancellationToken = default);
    }
}
