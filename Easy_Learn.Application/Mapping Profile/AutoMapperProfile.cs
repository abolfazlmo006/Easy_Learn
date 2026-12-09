global using AutoMapper;
using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;
using Easy_Learn.Application.DTOs.TeacherDto;
using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Mapping_Profile
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<RegisterDto, UserEntity>().ReverseMap();
            CreateMap<UserEntity, GetUserDto>();
            CreateMap<CreateCourseDto, CourseEntity>()
                .ForMember(d => d.Status, o => o.MapFrom(s => CourseStatusExtensions.FromString(s.Status)))
                .ReverseMap()
                .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString()));
            CreateMap<UpdateCourseDto, CourseEntity>()
                .ForMember(d => d.Status, o => o.MapFrom(s => CourseStatusExtensions.FromString(s.Status)))
                .ReverseMap()
                .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString()));
            CreateMap<RequestForTeacherEntity, RequestForTeacherDto>().ReverseMap();
            CreateMap<CreateCommentDto, CommentEntity>().ReverseMap();
            CreateMap<CreateCommentReplyDto, CommentReplyEntity>().ReverseMap();
            CreateMap<CreateCategoryDto, CategoryEntity>().ReverseMap();
            CreateMap<GetCategoryDto, CategoryEntity>().ReverseMap();
            CreateMap<CreateVideoDto, VideoEntity>().ReverseMap();
            CreateMap<VideosDto,VideoEntity>().ReverseMap();
            CreateMap<CreateQuestionCourseDto, QuestionCourseEntity>().ReverseMap();
            CreateMap<UpdateQuestionCourseDto, QuestionCourseEntity>().ReverseMap();
            CreateMap<CreateAnswerQuestionDto, AnswerQuestionEntity>().ReverseMap();
            
        }
    }
}
