using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ITeacherService
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task<Response> RequestForTeacher(RequestForTeacherDto dto , string UserName, CancellationToken cancellationToken = default);
        Task VerifyRequestForTeacher(int RequestForTeacher_Id, CancellationToken cancellationToken = default);
        Task<Response> RejectRequestForTeacher(int RequestForTeacher_Id, string reason, CancellationToken cancellationToken = default);
        Task<List<GetRequestForTeacherDto>> GetRequestForTeacher(CancellationToken cancellationToken = default);
    }
}
