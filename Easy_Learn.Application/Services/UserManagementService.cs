using Easy_Learn.Application.Contracts.Queries;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.Common;
using Easy_Learn.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Easy_Learn.Application.Services
{
    /// <summary>
    /// Admin user management facade. Reads and writes are split into
    /// <see cref="IUserQueryService"/> and <see cref="IUserCommandService"/> so
    /// this class only composes them behind the stable public interface.
    /// </summary>
    public class UserManagementService : IUserManagementService
    {
        private readonly IUserQueryService _query;
        private readonly IUserCommandService _command;

        public UserManagementService(IUserQueryService query, IUserCommandService command)
        {
            _query = query;
            _command = command;
        }

        /// <summary>
        /// Composition constructor kept for callers (and tests) that build the
        /// service by hand from its original dependencies. Internal so that the
        /// DI container only sees the composed constructor above.
        /// </summary>
        internal UserManagementService(
            IUserAccountManager userManager,
            IUserManagementQuery query,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IAuditService auditService)
            : this(
                new UserQueryService(userManager, query),
                new UserCommandService(userManager, unitOfWork, auditService))
        {
        }

        public Task<PagedDto<GetUserDto>> GetPaged(int page, int pageSize, string search, string role, string status, CancellationToken cancellationToken = default)
            => _query.GetPaged(page, pageSize, search, role, status, cancellationToken);

        public Task<GetUserDetailDto> GetById(string userId, CancellationToken cancellationToken = default)
            => _query.GetById(userId, cancellationToken);

        public Task<Response> UpdateRoles(UpdateUserRolesDto dto, string adminUserName, CancellationToken cancellationToken = default)
            => _command.UpdateRoles(dto, adminUserName, cancellationToken);

        public Task<Response> ToggleLock(string userId, string adminUserName, CancellationToken cancellationToken = default)
            => _command.ToggleLock(userId, adminUserName, cancellationToken);

        public Task<Response> ToggleEmailConfirm(string userId, string adminUserName, CancellationToken cancellationToken = default)
            => _command.ToggleEmailConfirm(userId, adminUserName, cancellationToken);

        public Task<Response> Delete(string userId, string adminUserName, CancellationToken cancellationToken = default)
            => _command.Delete(userId, adminUserName, cancellationToken);
    }
}
