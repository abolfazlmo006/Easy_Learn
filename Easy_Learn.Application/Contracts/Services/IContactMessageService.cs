using Easy_Learn.Application.DTOs.ContactDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IContactMessageService
    {
        Task<Response> SubmitAsync(CreateContactMessageDto dto, CancellationToken cancellationToken = default);
        Task<PagedDto<ContactMessageListDto>> GetPagedAsync(int page, int pageSize, string? search, string? status, CancellationToken cancellationToken = default);
        Task<ContactMessageDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<Response> UpdateStatusAsync(int id, ContactMessageStatus status, CancellationToken cancellationToken = default);
        Task<Response> ReplyAsync(int id, ReplyContactMessageDto dto, CancellationToken cancellationToken = default);
        Task<Response> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
