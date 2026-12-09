namespace Easy_Learn.Application.DTOs.Order_OrderDetail_Dto
{
    public class GetOrderListDto
    {
        public int Id { get; set; }
        public decimal TotalPrice { get; set; }
        public DateTime? BuyTime { get; set; }
        public bool FinalPrice { get; set; }
        public int Count_Course { get; set; }
    }
}
