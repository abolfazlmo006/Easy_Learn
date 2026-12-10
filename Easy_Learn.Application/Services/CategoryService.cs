using Easy_Learn.Application.DTOs.Category;
using Serilog;

namespace Easy_Learn.Application.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IMessageSender _messageSender;
        private readonly Serilog.ILogger _logger = Log.ForContext<CategoryService>();
        public CategoryService(IUnitOfWork unitOfWork, IMapper mapper, IMessageSender messageSender)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _messageSender = messageSender;
        }

        public async Task<Response> Add(CreateCategoryDto dto, CancellationToken cancellationToken = default)
        {
            var response = new Response();
            try
            {
                var map = _mapper.Map<CategoryEntity>(dto);
                await _unitOfWork.Category.Add(map, cancellationToken: cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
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
        }

        public async Task<List<GetCategoryDto>> GetAll(CancellationToken cancellationToken = default)
        {
            var categories = await _unitOfWork.Category.GetAll(cancellationToken: cancellationToken);
            // Read direction: explicit projection, never an entity -> DTO AutoMapper map.
            return categories
                .Select(c => new GetCategoryDto { Id = c.Id, Title = c.Title, Description = c.Description })
                .ToList();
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
    }
}
