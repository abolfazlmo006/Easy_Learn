using Easy_Learn.Application.DTOs.ContactDto;

namespace Easy_Learn.Application.Contracts.Repositories
{
    public interface IContactMessageRepository : IGenericRepository<ContactMessageEntity>
    {
        Task<PagedDto<ContactMessageListDto>> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            ContactMessageStatus? status,
            CancellationToken cancellationToken = default);
    }
}
