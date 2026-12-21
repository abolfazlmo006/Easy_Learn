using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.DTOs.NotificationDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.DTOs.UserDto
{
    public class ProfileUserDto
    {
        public string Email { get; set; }
        public string Full_Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Avatar { get; set; }
        public int UnreadNotificationCount { get; set; }
        public List<GetNotificationDto>? RecentNotifications { get; set; }
        public int CourseCount { get; set; }
        public int CommentCount { get; set; }
        public int QuestionCount { get; set; }
        public int AnswerCount { get; set; }
        public List<CourseListDto>? courses { get; set; }
        public List<GetQuestionCourseListDto>? questions { get; set; }
        public List<GetAnswerQuestionListDto>? answers { get; set; }
        public List<CommentsDto>? comments { get; set; }
    }
}
