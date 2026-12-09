namespace Easy_Learn.Domain.Enums
{
    /// <summary>
    /// Lifecycle of an order. The persisted flag is still <c>OrderEntity.FinalPrice</c>
    /// (bit column), so this enum is exposed as a computed, non-mapped property.
    /// </summary>
    public enum OrderStatus
    {
        Pending = 0,
        Paid = 1,
        Cancelled = 2
    }
}
