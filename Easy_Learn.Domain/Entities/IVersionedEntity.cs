namespace Easy_Learn.Domain.Entities
{
    /// <summary>
    /// Optimistic-concurrency marker for aggregates that more than one person can edit
    /// at the same time. <see cref="Version"/> is a concurrency token: every update is
    /// sent with the version that was read, and the database rejects it when someone
    /// else already changed the row. <see cref="Easy_Learn.Data.Easy_LearnDbContext"/>
    /// increments it centrally for modified entities, so services never set it by hand.
    /// </summary>
    public interface IVersionedEntity
    {
        int Version { get; set; }
    }
}
