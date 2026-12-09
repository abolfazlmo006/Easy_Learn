namespace Easy_Learn.Domain.Enums
{
    /// <summary>
    /// Review state of a "become a teacher" request. Persisted as its name (string).
    /// </summary>
    public enum RequestStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }
}
