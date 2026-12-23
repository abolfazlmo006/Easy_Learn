using AutoMapper;

namespace Easy_Learn.UI
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<DateTimeOffset, DateTime>().ConvertUsing(dto => dto.UtcDateTime);

            CreateMap<LoginDto, LoginVM>().ReverseMap();
            CreateMap<RegisterDto, RegisterVM>()
                .ForMember(d => d.Confirm_Password, opt => opt.Ignore()) // فقط برای اعتبارسنجی UI است، به API ارسال نمی‌شود
                .ReverseMap();
            CreateMap<ConfirmEmailDto, ConfirmEmailVM>().ReverseMap();
            CreateMap<ResetPasswordDto, ResetPasswordVM>().ReverseMap();
            CreateMap<GetOrderListDto, GetOrderListVM>().ReverseMap();
            CreateMap<ChangePasswordDto, ChangePasswordVM>().ReverseMap();
            CreateMap<GetAnswerQuestionListDto, GetAnswerQuestionListVM>().ReverseMap();
            CreateMap<GetNotificationDto, GetNotificationVM>().ReverseMap();
            CreateMap<GetOrderDetailDto, GetOrderDetailVM>().ReverseMap();
            CreateMap<CreateVideoDto, CreateVideoVM>().ReverseMap();
            CreateMap<VideosDto, VideosVM>().ReverseMap();
            CreateMap<GetRequestForTeacherDto, GetRequestForTeacherVM>().ReverseMap();
            CreateMap<RequestForTeacherDto, RequestForTeacherVM>().ReverseMap();
            CreateMap<CreateQuestionCourseDto, CreateQuestionCourseVM>().ReverseMap();
            CreateMap<GetQuestionCourseDetailDto, GetQuestionCourseDetailVM>().ReverseMap();
            CreateMap<GetQuestionCourseListDto, GetQuestionCourseListVM>().ReverseMap();
            CreateMap<UpdateQuestionCourseDto, UpdateQuestionCourseVM>().ReverseMap();
            CreateMap<CourseDetailDto, CourseDetailVM>().ReverseMap();
            CreateMap<CourseListDto, CourseListVM>().ReverseMap();
            CreateMap<CreateCourseDto, CreateCourseVM>().ReverseMap();
            CreateMap<UpdateCourseDto, UpdateCourseVM>().ReverseMap();
            CreateMap<CommentsDto, CommentsVM>().ReverseMap();
            CreateMap<CommentReplyDto, CommentReplyVM>().ReverseMap();
            CreateMap<UpdateCommentDto, UpdateCommentVM>().ReverseMap();
            CreateMap<CreateCommentDto, CreateCommentVM>().ReverseMap();
            CreateMap<CreateCategoryDto, CreateCategoryVM>().ReverseMap();
            CreateMap<GetCategoryDto, GetCategoryVM>().ReverseMap();
            CreateMap<GetCategoryDto, UpdateCategoryVM>();
            CreateMap<UpdateCategoryDto, UpdateCategoryVM>().ReverseMap();
            CreateMap<CreateAnswerQuestionDto, CreateAnswerQuestionVM>().ReverseMap();
            CreateMap<UpdateAnswerQuestionDto, UpdateAnswerQuestionVM>().ReverseMap();
            CreateMap<ProfileUserVM, ProfileUserDto>().ReverseMap();
            CreateMap<UserProfileDetailDto, ProfileUserVM>().ReverseMap();
            CreateMap<UserNotificationItemDto, GetNotificationVM>().ReverseMap();
            CreateMap<GetUserDto, GetUserVM>();
        }
    }
}
