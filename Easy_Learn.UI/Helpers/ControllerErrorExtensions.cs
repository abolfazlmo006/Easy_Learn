using System.Diagnostics;
using Easy_Learn.UI.Models;
using Easy_Learn.UI.Services;
using Microsoft.AspNetCore.Mvc;

namespace Easy_Learn.UI.Helpers
{
    /// <summary>
    /// The single "report + show the error page" outcome for a failed API call in a
    /// controller action that has nothing user-facing to fall back to. Keeping it in one
    /// place makes the per-action guard pattern uniform across all UI controllers.
    /// </summary>
    public static class ControllerErrorExtensions
    {
        public static ActionResult UiError(
            this Controller controller,
            IUiErrorReporter errorReporter,
            Exception exception,
            string action,
            string? extra = null)
        {
            errorReporter.Report(exception, action, extra);
            if (exception is Easy_Learn.UI.Services.Base.ApiException apiEx && apiEx.StatusCode == 404)
            {
                controller.Response.StatusCode = StatusCodes.Status404NotFound;
            }
            return controller.View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? controller.HttpContext.TraceIdentifier
            });
        }
    }
}
