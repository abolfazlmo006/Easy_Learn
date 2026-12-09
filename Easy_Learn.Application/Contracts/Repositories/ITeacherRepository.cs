global using Easy_Learn.Domain.Entities;
using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ITeacherRepository : IGenericRepository<TeacherEntity>
    {
        Task Delete(int Id);
        Task RequestForTeacher(RequestForTeacherEntity entity);
        Task<string> VerifyRequestForTeacher(int RequestForTeacher_Id);
        Task<bool> RejectRequestForTeacher(int RequestForTeacher_Id, string reason);
        Task<List<GetRequestForTeacherDto>> GetRequestForTeacher();
        /// <summary>Teacher profile (with its courses) of a user, or null.</summary>
        Task<TeacherEntity> GetByUserIdWithCourses(string userId);
        Task<bool> AnyByUserId(string userId);
    }
}
