using Easy_Learn.Application.DTOs.ContactDto;

namespace Easy_Learn.Infrastructure.Repositories
{
    public class ContactMessageRepository : GenericRepository<ContactMessageEntity>, IContactMessageRepository
    {
        private readonly Easy_LearnDbContext _context;

        public ContactMessageRepository(Easy_LearnDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<PagedDto<ContactMessageListDto>> GetPagedAsync(
            int page,
            int pageSize,
            string? search,
            ContactMessageStatus? status,
            CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);

            var query = _context.ContactMessages.AsNoTracking();

            if (status.HasValue)
            {
                query = query.Where(c => c.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(c =>
                    c.FullName.Contains(term) ||
                    c.Email.Contains(term) ||
                    c.Subject.Contains(term));
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ContactMessageListDto
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    Email = c.Email,
                    Phone = c.Phone,
                    Subject = c.Subject,
                    Status = c.Status.ToString(),
                    CreatedAt = c.CreatedAt,
                    RepliedAt = c.RepliedAt
                })
                .ToListAsync(cancellationToken);

            return Paging.ToPage(items, page, pageSize, total);
        }
    }
}
