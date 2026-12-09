using Easy_Learn.Application.DTOs.AnswerQuestionDto;
using Easy_Learn.Application.DTOs.CommentDto;
using Easy_Learn.Application.DTOs.QuestionCourseDto;

namespace Easy_Learn.Application.DTOs.UserDto
{
    public class ProfileUserDto
    {
        public string Email { get; set; }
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
