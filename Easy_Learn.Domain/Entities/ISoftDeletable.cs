namespace Easy_Learn.Domain.Entities
{
    /// <summary>
    /// Marks an aggregate root whose rows are hidden instead of physically deleted.
    /// The values are applied centrally by <c>Easy_LearnDbContext.SaveChanges</c>;
    /// services must never set them by hand.
    /// </summary>
    public interface ISoftDeletable
    {
        bool IsDeleted { get; set; }
        DateTime? DeletedAt { get; set; }
    }
}
