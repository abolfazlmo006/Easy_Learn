using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.Category.Validators;
using Serilog;

namespace Easy_learn.WebApi.Services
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

        public async Task<Response> Add(CreateCategoryDto dto)
        {
            var response = new Response();
            var validator = new CreateCategoryDtoValidator();
            var validationresult = await validator.ValidateAsync(dto);
            if (!validationresult.IsValid)
            {
                response.errors = validationresult.Errors.Select(e => e.ErrorMessage).ToList();
                response.Message = "عملیات افزودن دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            try
            {
                var map = _mapper.Map<CategoryEntity>(dto);
                await _unitOfWork.Category.Add(map);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception e)
            {
                // Error details for debugging - a generic message for the user
                _logger.Error(e, "CategoryService.Add failed for {Title}", dto?.Title);
                response.errors = new List<string> { e.Message };
                response.Message = "عملیات افزودن دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            response.Message = "عملیات افزودن دسته بندی با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }

        public async Task Delete(int Id)
        {
            await _unitOfWork.Category.Delete(Id);
        }

        public async Task<List<GetCategoryDto>> GetAll()
        {
            var categories = await _unitOfWork.Category.GetAll();
            var map = _mapper.Map<List<GetCategoryDto>>(categories);
            return map;
        }

        public async Task<Response> Update(UpdateCategoryDto dto , int Id)
        {
            var response = new Response();
            var validator = new UpdateCategoryDtoValidator();
            var validationresult = await validator.ValidateAsync(dto);
            if (!validationresult.IsValid)
            {
                response.errors = validationresult.Errors.Select(e => e.ErrorMessage).ToList();
                response.Message = "عملیات ویرایش دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            try
            {
                var category = await _unitOfWork.Category.GetById(Id);
                if (category == null)
                {
                    response.Message = "عملیات ویرایش دسته بندی با شکست مواجه شد";
                    response.SuccessFul = false;
                    return response;
                }
                category.Title = dto.Title;
                category.Description = dto.Description;
                await _unitOfWork.Category.Update(category);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.Error(e, "CategoryService.Update failed for {Id}", Id);
                response.errors = new List<string> { e.Message };
                response.Message = "عملیات ویرایش دسته بندی با شکست مواجه شد";
                response.SuccessFul = false;
                return response;
            }

            response.Message = "عملیات ویرایش دسته بندی با موفقیت انجام شد";
            response.SuccessFul = true;
            return response;
        }
    }
}
