using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using Easy_Learn.Domain.Enums;

namespace Easy_Learn.Domain.Entities
{
    public class CourseEntity : ISoftDeletable, IVersionedEntity
    {
        public int Id { get; set; }
        public int Version { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string Name { get; set; } = null!; // required column
        public string Short_Description { get; set; } = null!; // required column
        public string Description { get; set; } = null!; // required column
        public decimal Price { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime UpdateTime { get; set; }
        public int TeacherId { get; set; }
        public TeacherEntity Teacher { get; set; } = null!; // required relationship
        public CourseStatus Status { get; set; } = CourseStatus.Pending;
        public string Level_Course { get; set; } = null!; // required column
        public List<CourseEntityUserEntity>? Students { get; set; }
        public List<VideoEntity>? Videos { get; set; }
        public List<PrerequisiteEntity>? Prerequisites { get; set; }
        public List<CommentEntity>? Comments { get; set; }
        /// <summary>
        /// Compatibility shim for callers/DTOs that still read IsSuccess.
        /// It is derived from <see cref="Status"/> and is not persisted.
        /// </summary>
        [NotMapped]
        public bool IsSuccess => Status == CourseStatus.Approved;
        public string RejectReason { get; set; } = null!; // required column
        public bool IsFree { get; set; }
        public int Length { get; set; }
        public string Image { get; set; } = null!; // required column
        public List<OrderDetailEntity>? OrderDetails { get; set; }
        public int CategoryId { get; set; }
        public CategoryEntity Category { get; set; } = null!; // required relationship
        public List<QuestionCourseEntity>? QuestionsCourse { get; set; }
        public List<FavoriteEntity>? Favorites { get; set; }
    }
}
