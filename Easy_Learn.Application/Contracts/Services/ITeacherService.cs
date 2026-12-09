using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface ITeacherService
    {
        Task Delete(int Id);
        Task<Response> RequestForTeacher(RequestForTeacherDto dto , string UserName);
        Task VerifyRequestForTeacher(int RequestForTeacher_Id);
        Task<Response> RejectRequestForTeacher(int RequestForTeacher_Id, string reason);
        Task<List<GetRequestForTeacherDto>> GetRequestForTeacher();
    }
}
