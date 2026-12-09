namespace Easy_Learn.UI.ViewModels.UserVM
{
    public class GetOrderListVM
    {
        public int Id { get; set; }

        public decimal TotalPrice { get; set; }

        public DateTimeOffset? BuyTime { get; set; }

        public bool FinalPrice { get; set; }

        public int Count_Course { get; set; }
    }
}
