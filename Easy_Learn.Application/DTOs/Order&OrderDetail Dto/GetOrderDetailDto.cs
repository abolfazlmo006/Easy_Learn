namespace Easy_Learn.Application.DTOs.Order_OrderDetail_Dto
{
    public class GetOrderDetailDto
    {
        public int Id { get; set; }
        public List<CourseListDto> CourseListDtos { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? FinalyTime { get; set; }
    }
}
