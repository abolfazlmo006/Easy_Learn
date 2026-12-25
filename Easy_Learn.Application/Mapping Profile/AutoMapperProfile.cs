using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.Category;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.DTOs.ContactDto;
using Easy_Learn.Application.DTOs.CourseDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;
using Easy_Learn.Application.DTOs.TeacherDto;
using Easy_Learn.Application.DTOs.UserDto;
using Easy_Learn.Application.DTOs.VideoDto;

namespace Easy_Learn.Application.Mapping_Profile
{
    /// <summary>
    /// The API's single mapping strategy:
    /// <list type="bullet">
    /// <item>Read queries (entity -> DTO) use explicit projections in the repositories/services; no entity -> DTO map lives here.</item>
    /// <item>Write commands (DTO -> entity) use these one-way AutoMapper maps. There is no <c>ReverseMap</c>:
    /// every destination member is either mapped from the validated client payload or explicitly ignored so the
    /// service keeps ownership of identity, audit fields, navigation properties and moderation state.</item>
    /// </list>
    /// <see cref="MapperConfiguration.AssertConfigurationIsValid"/> is asserted in the API test project, so a new
    /// entity property forces an explicit decision here instead of being silently copied.
    /// </summary>
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            // ------------------------------------------------------------ users
            CreateMap<RegisterDto, UserEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.NormalizedUserName, o => o.Ignore())
                .ForMember(d => d.NormalizedEmail, o => o.Ignore())
                .ForMember(d => d.EmailConfirmed, o => o.Ignore())
                .ForMember(d => d.PasswordHash, o => o.Ignore())
                .ForMember(d => d.SecurityStamp, o => o.Ignore())
                .ForMember(d => d.ConcurrencyStamp, o => o.Ignore())
                .ForMember(d => d.PhoneNumber, o => o.Ignore())
                .ForMember(d => d.PhoneNumberConfirmed, o => o.Ignore())
                .ForMember(d => d.TwoFactorEnabled, o => o.Ignore())
                .ForMember(d => d.LockoutEnd, o => o.Ignore())
                .ForMember(d => d.LockoutEnabled, o => o.Ignore())
                .ForMember(d => d.AccessFailedCount, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore())
                .ForMember(d => d.IsDeleted, o => o.Ignore())
                .ForMember(d => d.DeletedAt, o => o.Ignore())
                .ForMember(d => d.Avatar, o => o.Ignore())
                .ForMember(d => d.Teacher, o => o.Ignore())
                .ForMember(d => d.Courses, o => o.Ignore())
                .ForMember(d => d.RequestForTeacher, o => o.Ignore())
                .ForMember(d => d.Comments, o => o.Ignore())
                .ForMember(d => d.Orders, o => o.Ignore())
                .ForMember(d => d.QuestionsCourse, o => o.Ignore())
                .ForMember(d => d.AnswersQuestion, o => o.Ignore())
                .ForMember(d => d.Favorites, o => o.Ignore())
                .ForMember(d => d.Notifications, o => o.Ignore());

            // ---------------------------------------------------------- courses
            CreateMap<CreateCourseDto, CourseEntity>()
                .ForMember(d => d.Status, o => o.MapFrom(s => CourseStatusExtensions.FromString(s.Status)))
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore())
                .ForMember(d => d.IsDeleted, o => o.Ignore())
                .ForMember(d => d.DeletedAt, o => o.Ignore())
                .ForMember(d => d.CreateTime, o => o.Ignore())
                .ForMember(d => d.UpdateTime, o => o.Ignore())
                .ForMember(d => d.TeacherId, o => o.Ignore())
                .ForMember(d => d.Teacher, o => o.Ignore())
                .ForMember(d => d.Students, o => o.Ignore())
                .ForMember(d => d.Videos, o => o.Ignore())
                .ForMember(d => d.Prerequisites, o => o.Ignore())
                .ForMember(d => d.Comments, o => o.Ignore())
                .ForMember(d => d.RejectReason, o => o.Ignore())
                .ForMember(d => d.Length, o => o.Ignore())
                .ForMember(d => d.OrderDetails, o => o.Ignore())
                .ForMember(d => d.Category, o => o.Ignore())
                .ForMember(d => d.QuestionsCourse, o => o.Ignore())
                .ForMember(d => d.Favorites, o => o.Ignore());

            // Partial update of a tracked course: only the editable fields are copied.
            // Price is kept when the client omits it and Status is applied by the service
            // (only admins may change moderation state).
            CreateMap<UpdateCourseDto, CourseEntity>()
                .ForMember(d => d.Price, o => o.MapFrom((s, d) => s.Price ?? d.Price))
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore())
                .ForMember(d => d.IsDeleted, o => o.Ignore())
                .ForMember(d => d.DeletedAt, o => o.Ignore())
                .ForMember(d => d.CreateTime, o => o.Ignore())
                .ForMember(d => d.UpdateTime, o => o.Ignore())
                .ForMember(d => d.TeacherId, o => o.Ignore())
                .ForMember(d => d.Teacher, o => o.Ignore())
                .ForMember(d => d.Students, o => o.Ignore())
                .ForMember(d => d.Videos, o => o.Ignore())
                .ForMember(d => d.Prerequisites, o => o.Ignore())
                .ForMember(d => d.Comments, o => o.Ignore())
                .ForMember(d => d.RejectReason, o => o.Ignore())
                .ForMember(d => d.Length, o => o.Ignore())
                .ForMember(d => d.OrderDetails, o => o.Ignore())
                .ForMember(d => d.Category, o => o.Ignore())
                .ForMember(d => d.QuestionsCourse, o => o.Ignore())
                .ForMember(d => d.Favorites, o => o.Ignore());

            // --------------------------------------------------- teacher requests
            CreateMap<RequestForTeacherDto, RequestForTeacherEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.CreatedTime, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.RejectReason, o => o.Ignore())
                .ForMember(d => d.VerifiedTime, o => o.Ignore());

            // --------------------------------------------------------- comments
            CreateMap<CreateCommentDto, CommentEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.IsDeleted, o => o.Ignore())
                .ForMember(d => d.DeletedAt, o => o.Ignore())
                .ForMember(d => d.IsSuccess, o => o.Ignore())
                .ForMember(d => d.CreateTime, o => o.Ignore())
                .ForMember(d => d.ModifiedAt, o => o.Ignore())
                .ForMember(d => d.CourseId, o => o.Ignore())
                .ForMember(d => d.Course, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore());

            // -------------------------------------------------------- categories
            CreateMap<CreateCategoryDto, CategoryEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Courses, o => o.Ignore());

            CreateMap<UpdateCategoryDto, CategoryEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Courses, o => o.Ignore());

            // ------------------------------------------------------------ videos
            CreateMap<CreateVideoDto, VideoEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CourseId, o => o.Ignore())
                .ForMember(d => d.Course, o => o.Ignore())
                .ForMember(d => d.IsSuccess, o => o.Ignore());

            // --------------------------------------------------------- questions
            CreateMap<CreateQuestionCourseDto, QuestionCourseEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CreatedTime, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore())
                .ForMember(d => d.Course, o => o.Ignore())
                .ForMember(d => d.AnswersQuestion, o => o.Ignore());

            CreateMap<CreateAnswerQuestionDto, AnswerQuestionEntity>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CreatedTime, o => o.Ignore())
                .ForMember(d => d.QuestionCourse, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.User, o => o.Ignore());

            // -------------------------------------------------- contact messages
            CreateMap<CreateContactMessageDto, ContactMessageEntity>()
                .ForMember(d => d.FullName, o => o.MapFrom(s => s.FullName.Trim()))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Email.Trim()))
                .ForMember(d => d.Phone, o => o.MapFrom(s => string.IsNullOrWhiteSpace(s.Phone) ? null : s.Phone.Trim()))
                .ForMember(d => d.Subject, o => o.MapFrom(s => s.Subject.Trim()))
                .ForMember(d => d.Message, o => o.MapFrom(s => s.Message.Trim()))
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.UserId, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForMember(d => d.ReadAt, o => o.Ignore())
                .ForMember(d => d.AdminReply, o => o.Ignore())
                .ForMember(d => d.RepliedAt, o => o.Ignore())
                .ForMember(d => d.RepliedBy, o => o.Ignore())
                .ForMember(d => d.IsDeleted, o => o.Ignore())
                .ForMember(d => d.DeletedAt, o => o.Ignore());
        }
    }
}
