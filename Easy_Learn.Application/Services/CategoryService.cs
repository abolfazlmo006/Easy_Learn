using Easy_Learn.Application.DTOs.Category;
using Microsoft.Extensions.Caching.Memory;
using Serilog;

namespace Easy_Learn.Application.Services
{
    public class CategoryService : ICategoryService
    {
        /// <summary>
        /// Shared reference-data key. Categories change rarely and are read on nearly
        /// every course page and admin dropdown, so the materialized DTO list is cached
        /// under one process-wide key (never per user).
        /// </summary>
        internal const string CategoriesCacheKey = "reference:categories";

        /// <summary>Short absolute TTL: a stale list can outlive a missed invalidation by at most this long.</summary>
        internal static readonly TimeSpan CategoriesCacheTtl = TimeSpan.FromMinutes(5);

        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IMessageSender _messageSender;
        private readonly IMemoryCache _cache;
        private readonly Serilog.ILogger _logger = Log.ForContext<CategoryService>();
        public CategoryService(IUnitOfWork unitOfWork, IMapper mapper, IMessageSender messageSender, IMemoryCache cache)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _messageSender = messageSender;
            _cache = cache;
        }

        public async Task<Response> Add(CreateCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            try
            {
                var map = _mapper.Map<CategoryEntity>(dto);
                await _unitOfWork.Category.Add(map, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
                InvalidateCategories();
            }
            catch (Exception e)
            {
                // Error details for debugging - a generic message for the user
                _logger.Error(e, "CategoryService.Add failed for {Title}", dto?.Title);
                response.errors = new List<string> { e.Message };
                response.Message = "عملیات افزودن دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unexpected;
                return response;
            }

            response.Message = "عملیات افزودن دسته بندی با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int Id, CancellationToken cancellationToken = default)
        {
            await _unitOfWork.Category.Delete(Id, cancellationToken: cancellationToken);
            InvalidateCategories();
        }

        public async Task<List<GetCategoryDto>> GetAll(CancellationToken cancellationToken = default)
        {
            if (_cache.TryGetValue(CategoriesCacheKey, out IReadOnlyList<GetCategoryDto>? cached) && cached is not null)
            {
                return Clone(cached);
            }

            var categories = await _unitOfWork.Category.GetAll(cancellationToken: cancellationToken);
            // Read direction: explicit projection, never an entity -> DTO AutoMapper map.
            var projected = categories
                .Select(c => new GetCategoryDto { Id = c.Id, Title = c.Title, Description = c.Description })
                .ToList();

            _cache.Set<IReadOnlyList<GetCategoryDto>>(CategoriesCacheKey, projected, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CategoriesCacheTtl
            });

            return Clone(projected);
        }

        public async Task<Response> Update(UpdateCategoryDto dto , int Id, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            try
            {
                var category = await _unitOfWork.Category.GetById(Id, cancellationToken: cancellationToken);
                if (category == null)
                {
                    response.Message = "عملیات ویرایش دسته بندی با شکست مواجه شد";
                    response.SuccessFul = false;
                    response.ErrorType = ResponseErrorType.NotFound;
                    return response;
                }
                _mapper.Map(dto, category);
                await _unitOfWork.Category.Update(category, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
                InvalidateCategories();
            }
            catch (Exception e)
            {
                _logger.Error(e, "CategoryService.Update failed for {Id}", Id);
                response.errors = new List<string> { e.Message };
                response.Message = "عملیات ویرایش دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                response.ErrorType = ResponseErrorType.Unexpected;
                return response;
            }

            response.Message = "عملیات ویرایش دسته بندی با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        /// <summary>Evicted by every write so the next read reflects the change immediately.</summary>
        private void InvalidateCategories() => _cache.Remove(CategoriesCacheKey);

        /// <summary>
        /// Callers get fresh DTO instances: mutating a returned object can never poison
        /// the shared cached list.
        /// </summary>
        private static List<GetCategoryDto> Clone(IReadOnlyList<GetCategoryDto> source) =>
            source.Select(c => new GetCategoryDto { Id = c.Id, Title = c.Title, Description = c.Description }).ToList();
    }
}
