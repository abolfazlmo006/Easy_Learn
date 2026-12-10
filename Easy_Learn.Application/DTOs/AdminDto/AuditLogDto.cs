namespace Easy_Learn.Application.DTOs.AdminDto
{
    /// <summary>
    /// Read model of an audit-log row. Mirrors <c>AuditLogEntity</c> one-to-one and is
    /// produced by an explicit projection in the repository, so controllers never
    /// return a persistence entity.
    /// </summary>
    public class AuditLogDto
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public DateTime DateTime { get; set; }
        public string Details { get; set; }
    }
}
