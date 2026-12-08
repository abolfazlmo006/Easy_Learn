namespace Easy_Learn.UI.ViewModels
{
    /// <summary>
    /// ViewModel for displaying audit logs in the admin panel.
    /// DateTime comes from the API as UTC and is converted to Iran time for display.
    /// </summary>
    public class AuditLogVM
    {
        public long Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string IpAddress { get; set; }
        public DateTime DateTime { get; set; }

        /// <summary>Technical error details - stack trace or request curl (errors only)</summary>
        public string Details { get; set; }

        /// <summary>UTC -> Iran time (UTC+3:30)</summary>
        public DateTime IranTime => DateTime.AddHours(3.5);

        /// <summary>Is this record a reported error?</summary>
        public bool IsError => !string.IsNullOrEmpty(Action) && Action.StartsWith("Error[");
    }
}
