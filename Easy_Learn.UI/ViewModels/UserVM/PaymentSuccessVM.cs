using System;
using System.Collections.Generic;

namespace Easy_Learn.UI.ViewModels.UserVM
{
    /// <summary>
    /// Summary shown on the post-payment result page. The purchase itself is
    /// already committed, so every field here is best-effort and optional.
    /// </summary>
    public class PaymentSuccessVM
    {
        public int? OrderId { get; set; }

        public decimal TotalPrice { get; set; }

        public DateTimeOffset? BuyTime { get; set; }

        public List<PaymentSuccessCourseVM> Courses { get; set; } = new();
    }

    public class PaymentSuccessCourseVM
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string TeacherName { get; set; }

        public bool IsFree { get; set; }

        public decimal Price { get; set; }
    }
}
