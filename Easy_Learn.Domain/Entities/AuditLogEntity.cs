using System;

namespace Easy_Learn.Domain.Entities
{
    /// <summary>
    /// Audit log - records important user actions for the admin report.
    /// UserName is stored as a string (no FK) so logs
    /// survive even after the user is deleted.
    /// </summary>
    public class AuditLogEntity
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public DateTime DateTime { get; set; }
        /// <summary>
        /// Technical error details - stack trace or full HTTP request (only for error actions)
        /// </summary>
        public string Details { get; set; }
    }
}
