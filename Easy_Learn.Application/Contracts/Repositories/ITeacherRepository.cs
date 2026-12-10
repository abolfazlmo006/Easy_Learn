global using Easy_Learn.Domain.Entities;
using Easy_Learn.Application.DTOs.TeacherDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface ITeacherRepository : IGenericRepository<TeacherEntity>
    {
        Task Delete(int Id, CancellationToken cancellationToken = default);
        Task RequestForTeacher(RequestForTeacherEntity entity, CancellationToken cancellationToken = default);
        Task<string> VerifyRequestForTeacher(int RequestForTeacher_Id, CancellationToken cancellationToken = default);
        Task<bool> RejectRequestForTeacher(int RequestForTeacher_Id, string reason, CancellationToken cancellationToken = default);
        Task<List<GetRequestForTeacherDto>> GetRequestForTeacher(CancellationToken cancellationToken = default);
        /// <summary>Teacher profile (with its courses) of a user, or null.</summary>
        Task<TeacherEntity> GetByUserIdWithCourses(string userId, CancellationToken cancellationToken = default);
        Task<bool> AnyByUserId(string userId, CancellationToken cancellationToken = default);
    }
}
