namespace Easy_Learn.UI.Services.ErrorReporting;

/// <summary>
/// One caught UI error, queued for delivery to the API audit log by
/// <see cref="UiErrorReportWorker"/>.
/// </summary>
public sealed record ErrorReport(string Url, string Message, string StackTrace);
